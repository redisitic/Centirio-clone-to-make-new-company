using Microsoft.AspNetCore.Mvc;
using ShipmentAPI.Models;
using ShipmentAPI.Services;
using System.ComponentModel.DataAnnotations;
using ValidationException = ShipmentAPI.Services.ValidationException;

namespace ShipmentAPI.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ShipmentsController : ControllerBase
    {
        private readonly IShipmentService _shipmentService;

        public ShipmentsController(IShipmentService shipmentService)
        {
            _shipmentService = shipmentService;
        }

        /// <summary>
        /// Get all shipments or a specific shipment by OrderNo
        /// </summary>
        /// <param name="orderNo">Optional OrderNo to filter by</param>
        [HttpGet]
        public ActionResult<object> GetShipments([FromQuery] string? orderNo = null)
        {
            try
            {
                if (!string.IsNullOrEmpty(orderNo))
                {
                    var shipment = _shipmentService.GetShipmentByOrderNo(orderNo);
                    if (shipment == null)
                    {
                        return NotFound(new { message = $"Shipment with OrderNo '{orderNo}' not found" });
                    }
                    return Ok(shipment);
                }

                var shipments = _shipmentService.GetAllShipments();
                return Ok(shipments);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred", error = ex.Message });
            }
        }

        /// <summary>
        /// Create a new shipment
        /// </summary>
        [HttpPost]
        public async Task<ActionResult<ShipmentResponseDto>> CreateShipment([FromBody] CreateShipmentDto dto)
        {
            try
            {
                var shipment = await _shipmentService.CreateShipment(dto);
                return CreatedAtAction(nameof(GetShipments), new { orderNo = shipment.OrderNo }, shipment);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred", error = ex.Message });
            }
        }

        /// <summary>
        /// Update an existing shipment
        /// </summary>
        [HttpPut("{orderNo}")]
        public async Task<ActionResult<ShipmentResponseDto>> UpdateShipment(string orderNo, [FromBody] UpdateShipmentDto dto)
        {
            try
            {
                var shipment = await _shipmentService.UpdateShipment(orderNo, dto);
                if (shipment == null)
                {
                    return NotFound(new { message = $"Shipment with OrderNo '{orderNo}' not found" });
                }
                return Ok(shipment);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred", error = ex.Message });
            }
        }

        /// <summary>
        /// Delete a shipment and all its parcels
        /// </summary>
        [HttpDelete("{orderNo}")]
        public async Task<ActionResult> DeleteShipment(string orderNo)
        {
            try
            {
                var deleted = await _shipmentService.DeleteShipment(orderNo);
                if (!deleted)
                {
                    return NotFound(new { message = $"Shipment with OrderNo '{orderNo}' not found" });
                }
                return Ok(new { message = $"Shipment '{orderNo}' and all its parcels deleted successfully" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred", error = ex.Message });
            }
        }

        /// <summary>
        /// Get all parcels for a specific shipment
        /// </summary>
        [HttpGet("{orderNo}/parcels")]
        public ActionResult<List<ParcelResponseDto>> GetParcels(string orderNo)
        {
            try
            {
                var shipment = _shipmentService.GetShipmentByOrderNo(orderNo);
                if (shipment == null)
                {
                    return NotFound(new { message = $"Shipment with OrderNo '{orderNo}' not found" });
                }

                var parcels = _shipmentService.GetParcelsByShipment(orderNo);
                return Ok(parcels);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred", error = ex.Message });
            }
        }

        /// <summary>
        /// Create a new parcel under a shipment
        /// </summary>
        [HttpPost("parcels")]
        public async Task<ActionResult<ParcelResponseDto>> CreateParcel([FromBody] CreateParcelDto dto)
        {
            try
            {
                var parcel = await _shipmentService.CreateParcel(dto);
                return CreatedAtAction(nameof(GetParcels), new { orderNo = dto.OrderNo }, parcel);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred", error = ex.Message });
            }
        }

        /// <summary>
        /// Update an existing parcel
        /// </summary>
        [HttpPut("{orderNo}/parcels/{parcelNo}")]
        public async Task<ActionResult<ParcelResponseDto>> UpdateParcel(string orderNo, int parcelNo, [FromBody] UpdateParcelDto dto)
        {
            try
            {
                var parcel = await _shipmentService.UpdateParcel(orderNo, parcelNo, dto);
                if (parcel == null)
                {
                    return NotFound(new { message = $"Parcel {parcelNo} not found in shipment '{orderNo}'" });
                }
                return Ok(parcel);
            }
            catch (ValidationException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred", error = ex.Message });
            }
        }

        /// <summary>
        /// Delete a specific parcel
        /// </summary>
        [HttpDelete("{orderNo}/parcels/{parcelNo}")]
        public async Task<ActionResult> DeleteParcel(string orderNo, int parcelNo)
        {
            try
            {
                var deleted = await _shipmentService.DeleteParcel(orderNo, parcelNo);
                if (!deleted)
                {
                    return NotFound(new { message = $"Parcel {parcelNo} not found in shipment '{orderNo}'" });
                }
                return Ok(new { message = $"Parcel {parcelNo} deleted successfully from shipment '{orderNo}'" });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred", error = ex.Message });
            }
        }
    }
}