// Handler xử lý: lấy thông tin file của một chứng từ (đường dẫn, loại, tên gốc, xem trực tiếp được không); không có dòng hoặc
using Fin.Infrastructure.Finance.Interfaces;
using Fin.Infrastructure.Shared.ErrorCodes;
using Fin.Infrastructure.Shared.Wrappers;
using Fin.Model.Dto.Finance.Responses;
using Fin.Service.Finance.Services;
using MediatR;

namespace Fin.Service.Finance.UseCases.Attachments.Queries.Handlers
{
    /// <summary>
    /// Handler MediatR: lấy thông tin file của một chứng từ (đường dẫn, loại, tên gốc, xem trực tiếp được không); không có dòng hoặc
    /// </summary>
    public sealed class GetAttachmentFileHandler : IRequestHandler<GetAttachmentFileQuery, Response<AttachmentFileResponse>>
    {
        private readonly IFinanceUnitOfWork _unitOfWork;
        private readonly IAttachmentFileStore _fileStore;

        /// <summary>Nhận các phụ thuộc từ DI.</summary>
        public GetAttachmentFileHandler(IFinanceUnitOfWork unitOfWork, IAttachmentFileStore fileStore)
        {
            _unitOfWork = unitOfWork;
            _fileStore = fileStore;
        }

        /// <summary>
        /// Lấy thông tin file của một chứng từ (đường dẫn, loại, tên gốc, xem trực tiếp được không); không có dòng hoặc
        /// file đã mất thì báo không tìm thấy.
        /// </summary>
        public async Task<Response<AttachmentFileResponse>> Handle(GetAttachmentFileQuery request, CancellationToken cancellationToken)
        {
            var attachment = await _unitOfWork.AttachmentRepository.GetByIdAsync(request.Id, cancellationToken);
            var path = attachment is null ? null : _fileStore.GetPath(attachment.StoredName);
            if (attachment is null || !File.Exists(path))
            {
                return Response<AttachmentFileResponse>.Fail(ErrorCodeEnum.ATT_ERR_001);
            }

            return Response<AttachmentFileResponse>.Ok(new AttachmentFileResponse
            {
                Path = path!,
                ContentType = attachment.ContentType,
                OriginalName = attachment.OriginalName,
                CanPreview = AttachmentRules.CanPreview(attachment.ContentType),
            });
        }
    }
}
