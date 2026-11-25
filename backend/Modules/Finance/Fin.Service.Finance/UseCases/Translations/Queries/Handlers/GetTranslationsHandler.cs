// Handler xử lý: lấy toàn bộ từ điển dịch, sắp theo chữ gốc.
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Translations.Queries.Handlers
{
    /// <summary>Handler MediatR: lấy toàn bộ từ điển dịch, sắp theo chữ gốc.</summary>
    public sealed class GetTranslationsHandler : IRequestHandler<GetTranslationsQuery, Response<List<TranslationResponse>>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetTranslationsHandler(IFinanceUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>Lấy toàn bộ từ điển dịch, sắp theo chữ gốc.</summary>
        public async Task<Response<List<TranslationResponse>>> Handle(GetTranslationsQuery request, CancellationToken cancellationToken)
        {
            var rows = await _unitOfWork.TranslationRepository.GetAllAsync(cancellationToken);
            return Response<List<TranslationResponse>>.Ok(rows.Select(TranslationRules.ToResponse).ToList());
        }
    }
}
