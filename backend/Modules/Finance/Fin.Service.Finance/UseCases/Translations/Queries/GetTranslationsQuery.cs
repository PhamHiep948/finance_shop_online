// Yêu cầu lấy toàn bộ từ điển dịch giao diện.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Translations.Queries
{
    /// <summary>Yêu cầu lấy toàn bộ từ điển dịch giao diện.</summary>
    public sealed class GetTranslationsQuery : IRequest<Response<List<TranslationResponse>>>
    {
    }
}
