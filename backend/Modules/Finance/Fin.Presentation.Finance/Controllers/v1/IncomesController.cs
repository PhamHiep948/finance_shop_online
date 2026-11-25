// API /api/v1/incomes: khoản thu: các API chung của khoản thu / chi với loại INCOME, thêm API tiền xưởng / ship.
using Asp.Versioning;
using Fin.Domain.Finance.Constants;
using Fin.Model.Dto.Finance.Requests;
using Fin.Service.Finance.UseCases.LedgerEntries.Commands;
using Microsoft.AspNetCore.Mvc;

namespace Fin.Presentation.Finance.Controllers.v1
{
    /// <summary>Khoản thu: các API chung của khoản thu / chi với loại INCOME, thêm API tiền xưởng / ship.</summary>
    [ApiVersion("1.0")]
    [Route("api/v{version:apiVersion}/incomes")]
    public sealed class IncomesController : LedgerEntriesControllerBase
    {
        /// <summary>Loại khoản của controller này: khoản thu.</summary>
        protected override string Kind => LedgerKinds.Income;

        /// <summary>PUT /incomes/{id}/cost: lưu tiền xưởng / tiền ship của khoản thu (số tiền 0 = bỏ).</summary>
        [HttpPut("{id:long}/cost")]
        public async Task<IActionResult> SetCostAsync(long id, IncomeCostRequest request) =>
            Ok(await Mediator.Send(new SetIncomeCostCommand { IncomeId = id, Payload = request }));
    }
}
