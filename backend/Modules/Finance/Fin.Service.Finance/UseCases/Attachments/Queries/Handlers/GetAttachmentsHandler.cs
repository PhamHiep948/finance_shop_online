// Handler xử lý: lấy danh sách chứng từ của một khoản (khoản phải tồn tại và chưa xóa).
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using MediatR;

namespace Fin.Service.Finance.UseCases.Attachments.Queries.Handlers
{
    /// <summary>Handler MediatR: lấy danh sách chứng từ của một khoản (khoản phải tồn tại và chưa xóa).</summary>
    public sealed class GetAttachmentsHandler : IRequestHandler<GetAttachmentsQuery, Response<List<AttachmentResponse>>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetAttachmentsHandler(IFinanceUnitOfWork unitOfWork)
        {
            _unitOfWork = unitOfWork;
        }

        /// <summary>Lấy danh sách chứng từ của một khoản (khoản phải tồn tại và chưa xóa).</summary>
        public async Task<Response<List<AttachmentResponse>>> Handle(GetAttachmentsQuery request, CancellationToken cancellationToken)
        {
            if (await _unitOfWork.LedgerEntryRepository.GetAsync(request.Kind, request.EntryId, cancellationToken) is null)
            {
                return Response<List<AttachmentResponse>>.Fail(ErrorCodeEnum.LED_ERR_001);
            }
            return Response<List<AttachmentResponse>>.Ok(await _unitOfWork.AttachmentRepository.GetByEntryAsync(request.EntryId, cancellationToken));
        }
    }
}
