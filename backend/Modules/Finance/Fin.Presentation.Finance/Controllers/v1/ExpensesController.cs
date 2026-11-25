// API /api/v1/expenses: khoản chi: các API chung của khoản thu / chi với loại EXPENSE.
using Asp.Versioning;
using Fin.Domain.Finance.Constants;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Khoản chi: các API chung của khoản thu / chi với loại EXPENSE.</summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/expenses")]
    public sealed class ExpensesController : LedgerEntriesControllerBase
    {
        /// <summary>Loại khoản của controller này: khoản chi.</summary>
        protected override string Kind => LedgerKinds.Expense;
    }
}
