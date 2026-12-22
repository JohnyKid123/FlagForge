namespace FlagForge.Domain.Evaluation;

public static class EvaluationReasons
{
    public const string FlagNotFound = "flag_not_found";
    public const string KillSwitch = "kill_switch";
    public const string EnvironmentDisabled = "environment_disabled";
    public const string TargetingMatch = "targeting_match";
    public const string TargetingExclude = "targeting_exclude";
    public const string RolloutIncluded = "rollout_included";
    public const string RolloutExcluded = "rollout_excluded";
    public const string DefaultEnabled = "default_enabled";
}
