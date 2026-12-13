namespace MyApp.Application.Dtos;

public static class ErrorCodes
{
    public const string ValidationFailed = "ValidationFailed";
    public const string EmailTaken = "EmailTaken";
    public const string UsernameTaken = "UsernameTaken";
    public const string UserNotFound = "UserNotFound";
    public const string NotATrainer = "NotATrainer";
    public const string ExerciseNotFound = "ExerciseNotFound";
    public const string TemplateNameTaken = "TemplateNameTaken";
    public const string TemplateNotFound = "TemplateNotFound";
    public const string TemplateAccessDenied = "TemplateAccessDenied";
    public const string InvalidCredentials = "InvalidCredentials";
    public const string GymNotFound = "GymNotFound";
    public const string DivisionNotFound = "DivisionNotFound";
    public const string SessionNotFound = "SessionNotFound";
    public const string SessionAccessDenied = "SessionAccessDenied";
    public const string InvalidSessionStatusTransition = "InvalidSessionStatusTransition";
    public const string GymNameTaken = "GymNameTaken";
    public const string RegionNotFound = "RegionNotFound";
    public const string ModerationAccessDenied = "MODERATION_ACCESS_DENIED";
    public const string CannotModerateSelf = "CANNOT_MODERATE_SELF";
    public const string CannotModerateTrainerOrAdmin = "CANNOT_MODERATE_TRAINER_OR_ADMIN";
    public const string RecordNotFound = "RecordNotFound";
    public const string RecordAccessDenied = "RecordAccessDenied";
    public const string ExerciseNameTaken = "ExerciseNameTaken";
    public const string AdminAccessRequired = "AdminAccessRequired";
}
