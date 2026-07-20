namespace Ballast.Application.Interfaces.Llm;

/// <summary>Multi-LLM adapter port (MAF §10) — implementations live under <c>Ballast.Adapters.Llm</c>.</summary>
public interface ILlmAdapter
{
    Task<LlmResponse> CompleteAsync(LlmRequest request, CancellationToken cancellationToken = default);
}
