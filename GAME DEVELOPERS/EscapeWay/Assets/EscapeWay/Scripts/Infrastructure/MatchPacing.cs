namespace EscapeWay.Infrastructure
{
    // Shared by presentation, footsteps and the asynchronous bot; gameplay clocks stay unscaled.
    public static class MatchPacing
    {
        public const float Move = .32f, Wall = .31f, Roll = .56f, OpeningQuotaHold = 1f;
        public const float ThrowWindup = .12f, BombFlight = .26f, ImpactLead = .035f;
        public const float Destruction = .29f, Damage = .16f, CountdownBeat = .3f;
        public const float CameraActionSpeed = 13f;
        public const int BotDecisionMilliseconds = 280;
    }
}
