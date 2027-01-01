// API /api/v1/expenses: khoản chi: các API chung của khoản thu / chi với loại EXPENSE, thêm API đánh dấu đã kiểm tra.
using Asp.Versioning;
using Fin.Domain.Finance.Constants;
using Fin.Model.Dto.Finance.Requests;
using Fin.Service.Finance.UseCases.LedgerEntries.Commands;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Khoản chi: các API chung của khoản thu / chi với loại EXPENSE, thêm API đánh dấu đã kiểm tra.</summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/expenses")]
    public sealed class ExpensesController : LedgerEntriesControllerBase
    {
        /// <summary>Loại khoản của controller này: khoản chi.</summary>
        protected override string Kind => LedgerKinds.Expense;

        /// <summary>PUT /expenses/{id}/check: đánh dấu đã kiểm tra (khóa khoản chi) hoặc bỏ kiểm tra.</summary>
        [HttpPut("{id:long}/check")]
        public async Task<IActionResult> SetCheckedAsync(long id, ExpenseCheckRequest request) =>
            Ok(await Mediator.Send(new SetExpenseCheckedCommand { ExpenseId = id, Checked = request.Checked }));
    }
}
