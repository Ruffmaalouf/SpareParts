using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using SpareParts.Api.Notifications;
using SpareParts.Domain.Inventory;
using SpareParts.Domain.Pricing;
using SpareParts.Infrastructure.Services;

namespace SpareParts.Api.Controllers
{
    [ApiController]
    [Route("api/parts")]
    [Authorize]
    public class PartsController : SparePartsControllerBase
    {
        private readonly PartsService _service;
        private readonly PartSearchService _searchService;
        private readonly PartsByCarService _byCarService;
        private readonly RelatedPartsService _relatedService;
        private readonly IHubContext<NotificationsHub> _notifications;
        private readonly ILogger<PartsController> _logger;
        private readonly ISubscriptionLimitService _subscriptionLimitService;

        public PartsController(
            PartsService service,
            PartSearchService searchService,
            PartsByCarService byCarService,
            RelatedPartsService relatedService,
            IHubContext<NotificationsHub> notifications,
            ILogger<PartsController> logger,
            ISubscriptionLimitService subscriptionLimitService)
        {
            _service = service;
            _searchService = searchService;
            _byCarService = byCarService;
            _relatedService = relatedService;
            _notifications = notifications;
            _logger = logger;
            _subscriptionLimitService = subscriptionLimitService;
        }

        [HttpGet]
        public ActionResult<IEnumerable<PartDto>> GetAll(
            [FromQuery] int? page = null,
            [FromQuery] int? pageSize = null,
            [FromQuery] int? usedCarId = null)
        {
            var pagination = NormalizeOptionalPagination(page, pageSize, maxPageSize: 5000);
            var result = _service.GetAll(pagination.Page, pagination.PageSize, usedCarId);
            if (pagination.IsPaged)
            {
                ApplyPaginationHeaders(pagination.Page, pagination.PageSize, result.TotalCount);
            }

            return Ok(result.Items);
        }

        /// <summary>One page of parts matching a name, part number, code or barcode, with counts per brand and category.</summary>
        [HttpGet("search")]
        public ActionResult<PartSearchResultDto> Search([FromQuery] PartSearchRequest request)
            => Ok(_searchService.Search(request));

        [HttpGet("summary")]
        public ActionResult<PartsSummaryDto> GetSummary([FromQuery] int mostInStock = 5)
            => Ok(_searchService.GetSummary(mostInStock));

        /// <summary>The number of linked parts and the best few to sell, for every donor car.</summary>
        [HttpGet("by-car")]
        public ActionResult<PartsByCarDto> GetByCar()
            => Ok(_byCarService.Get());

        /// <summary>The part itself and the parts with the same part number or name.</summary>
        [HttpGet("{id:int}/related")]
        public ActionResult<IReadOnlyList<PartDto>> GetRelated(int id, [FromQuery] bool similar = false)
            => Ok(_relatedService.Get(id, similar));

        [HttpGet("dead-stock")]
        public ActionResult<DeadStockReportDto> GetDeadStock(
            [FromQuery] int minDormantDays = 90,
            [FromQuery] int take = 25)
            => Ok(_service.GetDeadStock(minDormantDays, take));

        [HttpGet("{id:int}/stock")]
        public ActionResult<IReadOnlyList<PartStockDto>> GetStock(int id)
            => Ok(_service.GetStockByWarehouse(id));

        [HttpGet("{id:int}/listing-package")]
        public ActionResult<PartListingPackageDto> GetListingPackage(int id)
            => Ok(_service.BuildListingPackage(id));

        [HttpPost]
        public async Task<ActionResult<int>> Create(
            [FromBody] CreatePartRequest req,
            CancellationToken cancellationToken)
        {
            var id = _service.Create(req, CurrentUserId);
            await NotifyPartAddedAsync(id, req, cancellationToken);
            return Ok(id);
        }

        [HttpPut("{id:int}")]
        public IActionResult Update(int id, [FromBody] CreatePartRequest req)
        {
            _service.Update(id, req, CurrentUserId);
            return NoContent();
        }

        [HttpPut("{id:int}/price")]
        public IActionResult SetPrice(int id, [FromBody] SetPartPriceRequest req)
        {
            _service.SetSalePrice(id, req.SalePrice, CurrentUserId);
            return NoContent();
        }

        [HttpPut("{id:int}/usedcar")]
        public IActionResult UpdateUsedCar(int id, [FromBody] UpdatePartUsedCarRequest req)
        {
            _service.UpdateUsedCar(id, req.UsedCarId, CurrentUserId);
            return NoContent();
        }

        [HttpPost("{id:int}/transfer")]
        public IActionResult TransferStock(int id, [FromBody] TransferPartRequest req)
        {
            _service.TransferStock(id, req, CurrentUserId);
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public IActionResult Delete(int id)
        {
            _service.Delete(id);
            return NoContent();
        }

        private async Task NotifyPartAddedAsync(
            int id,
            CreatePartRequest request,
            CancellationToken cancellationToken)
        {
            try
            {
                await _notifications.Clients.All.SendAsync(
                    NotificationEvents.PartAdded,
                    PartAddedNotification.From(id, request),
                    cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Part {PartId} was saved, but the live notification could not be delivered.", id);
            }
        }

        [HttpPost("ai/notes")]
        public async Task<ActionResult<GeneratePartNotesResponse>> GenerateNotes(
            [FromBody] GeneratePartNotesRequest request,
            CancellationToken cancellationToken)
        {
            _subscriptionLimitService.EnsureFeatureEnabled(CurrentTenantId, FeatureCode.AiDescription, "AI Description & Price Suggestions");
            return Ok(await _service.GenerateNotesAsync(request, cancellationToken));
        }
    }
}
