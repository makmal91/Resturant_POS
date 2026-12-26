using POSSystem.Application.Ai.DTOs;

namespace POSSystem.Application.Ai.Interfaces;

/// <summary>
/// One predefined, read-only question. This is the only way the AI Assistant reaches data:
/// the model picks a function and its arguments, never a query.
/// </summary>
public interface IAiFunction
{
    string Name { get; }
    string Label { get; }
    string LabelRomanUrdu { get; }
    /// <summary>Tells the model when to use this function.</summary>
    string Description { get; }
    IReadOnlyList<AiFunctionParameter> Parameters { get; }

    /// <summary>The caller holds the permission for this data and the feature it needs is on.</summary>
    Task<bool> IsAllowedAsync(AiCaller caller, CancellationToken cancellationToken = default);

    /// <summary>Call only after <see cref="IsAllowedAsync"/> returned true.</summary>
    Task<AiFunctionResult> RunAsync(IReadOnlyDictionary<string, string> arguments, AiCaller caller, CancellationToken cancellationToken = default);
}

public interface IAiFunctionService
{
    /// <summary>The license includes AI and this user holds the AI Assistant permission.</summary>
    Task<bool> CanUseAssistantAsync(AiCaller caller);

    Task<IReadOnlyList<AiFunctionInfoDto>> ListAsync(AiCaller caller, CancellationToken cancellationToken = default);
    Task<AiFunctionResult> RunAsync(string name, IReadOnlyDictionary<string, string>? arguments, AiCaller caller, CancellationToken cancellationToken = default);
}
