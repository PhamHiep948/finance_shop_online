// Handler xử lý: lưu key / model / thứ tự thử của các nhà cung cấp AI nhập trên trang web vào ai.settings.json.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Finance.Options;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.AiSettings.Commands.Handlers
{
    /// <summary>Handler MediatR: lưu cài đặt AI nhập trên trang web; app dùng cài đặt mới ngay, không cần khởi động lại.</summary>
    public sealed class UpdateAiSettingsHandler : IRequestHandler<UpdateAiSettingsCommand, Response<AiSettingsResponse>>
    {
        private readonly IAiSettingsStore _store;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public UpdateAiSettingsHandler(IAiSettingsStore store)
        {
            _store = store;
        }

        /// <summary>
        /// Luồng: đọc cài đặt đang lưu → với từng nhà gửi lên: xóa key nếu chọn xóa, có key mới thì thay (bỏ trống = giữ key
        /// cũ, vì trang web không bao giờ nhận lại key đã lưu), Model / BaseUrl gửi lên thì thay → có thứ tự mới thì thay
        /// (đủ cả ba nhà) → ghi file → trả cài đặt mới với key đã che. Không đọc hay ghi database.
        /// </summary>
        public Task<Response<AiSettingsResponse>> Handle(UpdateAiSettingsCommand request, CancellationToken cancellationToken)
        {
            var settings = _store.Read();
            foreach (var item in request.Providers)
            {
                var provider = settings.Provider(item.Name);
                if (provider is null)
                {
                    continue;
                }
                if (item.ClearKey)
                {
                    provider.ApiKey = string.Empty;
                }
                else if (!string.IsNullOrWhiteSpace(item.ApiKey))
                {
                    provider.ApiKey = item.ApiKey.Trim();
                }
                if (item.Model is not null)
                {
                    provider.Model = item.Model.Trim();
                }
                if (item.BaseUrl is not null)
                {
                    provider.BaseUrl = item.BaseUrl.Trim().TrimEnd('/');
                }
            }
            if (request.Order.Count > 0)
            {
                settings.Order = [.. AiSettingsMapper.OrderOf(request.Order)];
            }

            _store.Save(settings);
            return Task.FromResult(Response<AiSettingsResponse>.Ok(AiSettingsMapper.ToResponse(settings)));
        }
    }
}
