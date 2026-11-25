// Yêu cầu lưu bản dịch tiếng Đức (và cờ "bỏ qua") của các chữ gốc đã gửi; chữ gốc chưa có thì thêm mới.
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Requests;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Translations.Commands
{
    /// <summary>
    /// Yêu cầu lưu bản dịch tiếng Đức (và cờ "bỏ qua") của các chữ gốc đã gửi; chữ gốc chưa có thì thêm mới.
    /// </summary>
    public sealed class SaveTranslationsCommand : IRequest<Response<List<TranslationResponse>>>
    {
        public List<TranslationRequest> Items { get; set; } = [];
    }
}
