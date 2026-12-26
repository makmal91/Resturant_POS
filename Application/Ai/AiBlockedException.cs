namespace POSSystem.Application.Ai;

/// <summary>A user-facing reason why a question cannot be answered.</summary>
public sealed record AiNotice(string Code, string Message, string MessageRomanUrdu);

public static class AiNotices
{
    public static readonly AiNotice NotAllowed = new("not_allowed",
        "You do not have permission to use the AI Assistant.",
        "Aap ko AI Assistant istemal karne ki ijazat nahi hai.");

    public static readonly AiNotice CouldNotFinish = new("could_not_finish",
        "The assistant could not finish this answer. Ask a shorter or simpler question.",
        "AI ye jawab mukammal nahi kar saka. Chhota ya aasaan sawal poochein.");

    public static readonly AiNotice NotLicensed = new("not_licensed",
        "Your license does not include the AI Assistant.",
        "Aap ke license mein AI Assistant shamil nahi hai.");

    public static readonly AiNotice Disabled = new("disabled",
        "The AI Assistant is turned off.",
        "AI Assistant band hai.");

    public static readonly AiNotice NotConfigured = new("not_configured",
        "The AI Assistant is not set up yet. Ask your administrator.",
        "AI Assistant abhi set nahi hua. Apne administrator se rabta karein.");

    public static readonly AiNotice MonthlyLimit = new("monthly_limit",
        "This month's AI question limit is used up.",
        "Is mahine ke AI sawalon ki had poori ho gayi hai.");

    public static readonly AiNotice DailyLimit = new("daily_limit",
        "Today's AI question limit is used up. Try again tomorrow.",
        "Aaj ke AI sawalon ki had poori ho gayi hai. Kal dobara koshish karein.");

    public static readonly AiNotice CostLimit = new("cost_limit",
        // Users are not told about money; the settings screen shows the System Admin the cost.
        "This month's AI limit is reached.",
        "Is mahine ki AI limit poori ho gayi hai.");

    public static readonly AiNotice QuestionTooLong = new("question_too_long",
        "Your question is too long. Please shorten it.",
        "Aap ka sawal bohat lamba hai. Isay chhota karein.");

    public static readonly AiNotice ProviderUnavailable = new("provider_unavailable",
        "The AI service is not available right now. Please try again later.",
        "AI service abhi available nahi. Thori dair baad koshish karein.");
}

public sealed class AiBlockedException : Exception
{
    public AiNotice Notice { get; }

    public AiBlockedException(AiNotice notice) : base(notice.Message)
    {
        Notice = notice;
    }
}
