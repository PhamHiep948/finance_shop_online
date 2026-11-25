// Bước kiểm tra dữ liệu chạy trước mọi request MediatR (command / query) bằng FluentValidation.
using FluentValidation;
using MediatR;

namespace Fin.Infrastructure.Shared.Behaviours
{
    /// <summary>
    /// Pipeline MediatR: trước khi handler chạy, chạy mọi validator của request; có lỗi thì dừng và báo lỗi.
    /// </summary>
    public sealed class ValidationBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
        where TRequest : notnull
    {
        private readonly IEnumerable<IValidator<TRequest>> _validators;

        /// <summary>Nhận danh sách validator đã đăng ký cho loại request này.</summary>
        public ValidationBehavior(IEnumerable<IValidator<TRequest>> validators)
        {
            _validators = validators;
        }

        /// <summary>
        /// Luồng: chạy song song mọi validator → gom các lỗi → có lỗi thì ném ValidationException (middleware trả 400
        /// kèm danh sách lỗi), không lỗi thì cho request đi tiếp tới handler.
        /// </summary>
        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
        {
            if (_validators.Any())
            {
                var context = new ValidationContext<TRequest>(request);
                var results = await Task.WhenAll(_validators.Select(v => v.ValidateAsync(context, cancellationToken)));
                var failures = results.SelectMany(r => r.Errors).Where(f => f is not null).ToList();
                if (failures.Count != 0)
                {
                    throw new Exceptions.ValidationException(failures);
                }
            }

            return await next();
        }
    }
}
