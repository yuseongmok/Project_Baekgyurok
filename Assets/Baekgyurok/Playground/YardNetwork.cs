using Fusion;

namespace Baekgyurok.Playground
{
    public sealed partial class TrainingPlayground
    {
        // Zero is ordinary training. Story state and both fighters are published on the same tick.
        [Networked] int Stage { get; set; }
        [Networked] int Following { get; set; }
        [Networked] float LessonSeconds { get; set; }
        [Networked] float StampTime { get; set; }
        [Networked] int FinisherDirection { get; set; }
        PlayerRef readyGuest;
        bool interrupted;

        [Rpc(RpcSources.All, RpcTargets.StateAuthority)]
        void RPC_YardReady(RpcInfo info = default)
        {
            if ((village || Stage == (int)Lesson.Pass) && info.Source != Runner.LocalPlayer)
                readyGuest = info.Source;
        }

        void InterruptLesson()
        {
            if (interrupted) return;
            interrupted = true;
            if (RoomSession.Current) RoomSession.Current.EndPrologue();
        }

        void TickLesson(float dt)
        {
            if (interrupted) return;
            if (Guest == PlayerRef.None || Guest != readyGuest)
            {
                if (lesson == Lesson.Free && Guest != PlayerRef.None) BeginLesson();
                return;
            }
            if (lesson == Lesson.Free) BeginLesson();
            Runner.TryGetInputForPlayer(Runner.LocalPlayer, out PlayerCommand host);
            Runner.TryGetInputForPlayer(Guest, out PlayerCommand guest);
            if (!DirectLesson(dt,null,host.SkipLesson))
            {
                AgeImpacts(dt);
                var before = state[0];
                if (Sparring) BeforeBout(dt);
                for (int i=Solo?1:0; i<2; i++)
                {
                    var input = i==0 ? host : guest;
                    input.Drop = false;
                    if (Solo && lesson != Lesson.Skill) input.Skill = false;
                    if (Sparring) GuideBout(i,ref input);
                    if (pending != Lesson.Free && i == GuideActor) input = default;
                    var actor = state[i];
                    Simulate(i,input,dt);
                    if (Solo) CheckLesson(actor);
                }
                if (Sparring) ResolveBout(before);
            }
            Stage = (int)lesson;
            Following = (int)pending;
            LessonSeconds = elapsedLesson;
            StampTime = completedAt;
            FinisherDirection = winningSide;
        }

        void ReadLesson()
        {
            if ((int)lesson != Stage)
            {
                Change((Lesson)Stage);
                training.lessonActive = lesson != Lesson.Free;
                training.sparring = Sparring || lesson == Lesson.Victory;
                if (lesson == Lesson.Free)
                {
                    ReleaseProps();
                    training.ClearTrails();
                    showHelp = true;
                }
            }
            pending = (Lesson)Following;
            elapsedLesson = LessonSeconds;
            completedAt = StampTime;
            winningSide = FinisherDirection;
        }
    }
}