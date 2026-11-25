// Handler xử lý: gom chữ web gặp trên màn hình: thêm chữ mới (chưa dịch) và ghi nhận trang đang hiện chữ.
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Translations.Commands.Handlers
{
    /// <summary>Handler MediatR: gom chữ web gặp trên màn hình: thêm chữ mới (chưa dịch) và ghi nhận trang đang hiện chữ.</summary>
    public sealed class DiscoverTranslationsHandler : IRequestHandler<DiscoverTranslationsCommand, Response<TranslationDiscoverResponse>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public DiscoverTranslationsHandler(IFinanceUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>
        /// Chuẩn hóa, bỏ trùng; chữ đã có trong từ điển thì chỉ ghi thêm trang (nếu có `Page` và chưa ghi), chữ chưa có thì
        /// thêm dòng mới (chưa dịch) kèm trang. Không có gì đổi thì không lưu. Trả về số chữ mới đã thêm.
        /// </summary>
        public async Task<Response<TranslationDiscoverResponse>> Handle(DiscoverTranslationsCommand request, CancellationToken cancellationToken)
        {
            var page = TranslationRules.CleanPage(request.Page);
            var sources = request.Sources.Select(Translation.Normalize).Where(x => x.Length > 0).Distinct().ToList();
            var known = (await _unitOfWork.TranslationRepository.GetByHashesAsync(sources.Select(Translation.HashOf).ToList(), cancellationToken))
                .ToDictionary(x => x.SourceHash);
            var fresh = sources.Where(x => !known.ContainsKey(Translation.HashOf(x))).ToList();
            var paged = known.Values.Count(row => TranslationRules.AddPage(row, page));
            foreach (var source in fresh)
            {
                var row = TranslationRules.NewRow(source);
                TranslationRules.AddPage(row, page);
                _unitOfWork.TranslationRepository.Add(row);
            }
            if (fresh.Count > 0 || paged > 0)
            {
                await _unitOfWork.CommitAsync(cancellationToken);
            }
            return Response<TranslationDiscoverResponse>.Ok(new TranslationDiscoverResponse { Added = fresh.Count });
        }
    }
}
