// Yêu cầu thêm các chữ web gặp trên màn hình; chữ chưa có được thêm vào (chưa dịch) để admin thấy và dịch.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Translations.Commands
{
    /// <summary>
    /// Yêu cầu thêm các chữ web gặp trên màn hình; chữ chưa có được thêm vào (chưa dịch) để admin thấy và dịch.
    /// </summary>
    public sealed class DiscoverTranslationsCommand : IRequest<Response<TranslationDiscoverResponse>>
    {
        public List<string> Sources { get; set; } = [];
    }
}
