// Yêu cầu xóa các chữ gốc đã gửi (kèm bản dịch); chữ còn hiện trên web sẽ được gom lại khi gặp lần sau.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Translations.Commands
{
    /// <summary>
    /// Yêu cầu xóa các chữ gốc đã gửi (kèm bản dịch); chữ còn hiện trên web sẽ được gom lại khi gặp lần sau.
    /// </summary>
    public sealed class DeleteTranslationsCommand : IRequest<Response<TranslationDeleteResponse>>
    {
        public List<string> Sources { get; set; } = [];
    }
}
