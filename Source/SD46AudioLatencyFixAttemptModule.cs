using MonoMod.Cil;

namespace Celeste.Mod.SD46AudioLatencyFixAttempt;

public class SD46AudioLatencyFixAttemptModule : EverestModule
{
    public static SD46AudioLatencyFixAttemptModule Instance { get; private set; } = default!;

    public SD46AudioLatencyFixAttemptModule()
    {
        Instance = this;
#if DEBUG
        // debug builds use verbose logging
        Logger.SetLogLevel(nameof(SD46AudioLatencyFixAttemptModule), LogLevel.Verbose);
#else
        // release builds use info logging to reduce spam in log files
        Logger.SetLogLevel(nameof(SD46AudioLatencyFixAttemptModule), LogLevel.Info);
#endif
    }

    public override void Load()
    {
        IL.Celeste.Audio.Init += ILAudioInit;
    }

    public override void Unload()
    {
        IL.Celeste.Audio.Init -= ILAudioInit;
    }

    private static void ILAudioInit(ILContext il)
    {
        // Everest replaces Audio.Init with its own method, so technically, this is an IL hook on an Everest method.
        // as such, it's likely to break in a future update

        ILCursor cur = new(il);

        /*
         [...]
         CheckFmod(FMOD.Studio.System.create(out system));
         
         system.getLowLevelSystem(out var lowLevelSystem);
         // setting the buffer size of an FMOD system only works when it hasn't been initialised yet,
         // therefore, our code must be injected before the system is initialised
          <-- SetBufferSize(lowLevelSystem);
         [...]
         
         CheckFmod(system.initialize(1024, flags, FMOD.INITFLAGS.NORMAL, IntPtr.Zero));
         [...]
         */

        cur.GotoNext(instr => instr.MatchLdloca(2)); // 2 is the index for lowLevelSystem local
        // getLowLevelSystem() is non-void returning and the unused return value must be discarded (popped)
        cur.GotoNext(MoveType.After, instr => instr.MatchPop()); // position the cursor after that instruction

        cur.EmitLdloc2(); // load lowLevelSystem onto the stack
        cur.EmitDelegate(SetBufferSize); // call SetBufferSize(), which takes lowLevelSystem as an argument

        static void SetBufferSize(FMOD.System system)
            => system.setDSPBufferSize(bufferlength: 512u, numbuffers: 4);
    }
}