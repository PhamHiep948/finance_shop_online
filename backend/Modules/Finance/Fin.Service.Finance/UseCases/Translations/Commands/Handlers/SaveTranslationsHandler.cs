// Handler xử lý: lưu bản dịch: cùng một chữ gốc gửi hai lần thì lấy lần sau cùng; chữ chưa có thì thêm dòng mới; gán bản dịch
using Fin.Domain.Finance.Constants;
using Fin.Domain.Finance.Entities;
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Translations.Commands.Handlers
{
    /// <summary>
    /// Handler MediatR: lưu bản dịch: cùng một chữ gốc gửi hai lần thì lấy lần sau cùng; chữ chưa có thì thêm dòng mới; gán bản dịch
    /// </summary>
    public sealed class SaveTranslationsHandler : IRequestHandler<SaveTranslationsCommand, Response<List<TranslationResponse>>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly AuditTrail _auditTrail;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public SaveTranslationsHandler(IFinanceUnitOfWork unitOfWork, AuditTrail auditTrail)
        {
            _unitOfWork = unitOfWork;
            _auditTrail = auditTrail;
        }

        /// <summary>
        /// Lưu bản dịch: cùng một chữ gốc gửi hai lần thì lấy lần sau cùng; chữ chưa có thì thêm dòng mới; gán bản dịch
        /// (trống = chưa dịch) và cờ bỏ qua → ghi lịch sử cho chữ có bản dịch / cờ bỏ qua thật sự đổi (trước → sau) → lưu
        /// (cùng một lần) → trả lại toàn bộ từ điển. Bản dịch không có id số nên dòng lịch sử ghi id 0, tên là chữ gốc.
        /// </summary>
        public async Task<Response<List<TranslationResponse>>> Handle(SaveTranslationsCommand request, CancellationToken cancellationToken)
        {
            var repository = _unitOfWork.TranslationRepository;
            var items = request.Items
                .Select(x => (Source: Translation.Normalize(x.Source), x.De, x.Ignored))
                .GroupBy(x => x.Source)
                .Select(g => g.Last())
                .ToList();
            var existing = (await repository.GetByHashesAsync(items.Select(x => Translation.HashOf(x.Source)).ToList(), cancellationToken))
                .ToDictionary(x => x.SourceHash);
            foreach (var item in items)
            {
                if (!existing.TryGetValue(Translation.HashOf(item.Source), out var row))
                {
                    row = TranslationRules.NewRow(item.Source);
                    repository.Add(row);
                }
                var before = (row.De, row.Ignored);
                row.De = TranslationRules.Clean(item.De);
                row.Ignored = item.Ignored;
                var changes = TranslationRules.Changes(before, (row.De, row.Ignored));
                if (changes.Count > 0)
                {
                    _auditTrail.Log(AuditActions.EntityTranslation, 0, AuditActions.Update, row.Source, "Bản dịch", changes);
                }
            }
            await _unitOfWork.CommitAsync(cancellationToken);

            var rows = await repository.GetAllAsync(cancellationToken);
            return Response<List<TranslationResponse>>.Ok(rows.Select(TranslationRules.ToResponse).ToList());
        }
    }
}
