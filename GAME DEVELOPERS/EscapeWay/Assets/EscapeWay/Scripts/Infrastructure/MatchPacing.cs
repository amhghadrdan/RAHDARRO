namespace EscapeWay.Infrastructure
{
    // Shared by presentation, footsteps and the asynchronous bot; gameplay clocks stay unscaled.
    public static class MatchPacing
    {
        public const float Move = .32f, Wall = .31f, Roll = .50f;
        public const float ThrowWindup = .12f, BombFlight = .28f, ImpactLead = .06f;
        public const float Destruction = .42f, Damage = .12f, CountdownBeat = .3f;
        public const float CameraActionSpeed = 8f;
        public const int BotDecisionMilliseconds = 280;
    }
}
