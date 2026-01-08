using ShipmentAPI.Models;
using ShipmentAPI.Validators;

namespace ShipmentAPI.Services
{
    public interface IShipmentService
    {
        Task<ShipmentResponseDto?> CreateShipment(CreateShipmentDto dto);
        Task<ShipmentResponseDto?> UpdateShipment(string orderNo, UpdateShipmentDto dto);
        Task<bool> DeleteShipment(string orderNo);
        ShipmentResponseDto? GetShipmentByOrderNo(string orderNo);
        List<ShipmentResponseDto> GetAllShipments();

        Task<ParcelResponseDto?> CreateParcel(CreateParcelDto dto);
        Task<ParcelResponseDto?> UpdateParcel(string orderNo, int parcelNo, UpdateParcelDto dto);
        Task<bool> DeleteParcel(string orderNo, int parcelNo);
        List<ParcelResponseDto> GetParcelsByShipment(string orderNo);
    }

    public class ShipmentService : IShipmentService
    {
        private readonly List<Shipment> _shipments = new();
        private int _nextIdCounter = 10000000; // Start from 10000000 for 8-digit IDs
        private readonly object _lock = new();
        private readonly IShipmentWebSocketManager _webSocketManager;

        public ShipmentService(IShipmentWebSocketManager webSocketManager)
        {
            _webSocketManager = webSocketManager;
        }

        private string GenerateId()
        {
            lock (_lock)
            {
                return (_nextIdCounter++).ToString();
            }
        }

        public async Task<ShipmentResponseDto?> CreateShipment(CreateShipmentDto dto)
        {
            var validation = ShipmentValidators.ValidateCreateShipment(dto);
            if (!validation.IsValid)
            {
                throw new ValidationException(validation.ErrorMessage ?? "Validation failed");
            }

            // Check if OrderNo already exists
            if (_shipments.Any(s => s.OrderNo == dto.OrderNo))
            {
                throw new ValidationException($"A shipment with OrderNo '{dto.OrderNo}' already exists");
            }

            var shipment = new Shipment
            {
                IdSHP = GenerateId(),
                OrderNo = dto.OrderNo,
                CreatedDate = dto.CreatedDate,
                CodeCar = dto.CodeCar,
                CodeSen = dto.CodeSen,
                OrderLines = new List<string>(dto.OrderLines),
                ParcelCount = 0
            };

            _shipments.Add(shipment);
            var response = MapToShipmentResponse(shipment);
            await _webSocketManager.BroadcastAsync(GetAllShipments(), "shipments");
            return response;
        }

        public async Task<ShipmentResponseDto?> UpdateShipment(string orderNo, UpdateShipmentDto dto)
        {
            var validation = ShipmentValidators.ValidateUpdateShipment(dto);
            if (!validation.IsValid)
            {
                throw new ValidationException(validation.ErrorMessage ?? "Validation failed");
            }

            var shipment = _shipments.FirstOrDefault(s => s.OrderNo == orderNo);
            if (shipment == null) return null;

            if (dto.CreatedDate.HasValue)
                shipment.CreatedDate = dto.CreatedDate;

            if (!string.IsNullOrEmpty(dto.CodeCar))
                shipment.CodeCar = dto.CodeCar;

            if (!string.IsNullOrEmpty(dto.CodeSen))
                shipment.CodeSen = dto.CodeSen;

            if (dto.OrderLines != null && dto.OrderLines.Count > 0)
            {
                // Check if any parcels have order lines that would become invalid
                foreach (var parcel in shipment.Parcels)
                {
                    var invalidLines = parcel.OrderLines.Where(ol => !dto.OrderLines.Contains(ol)).ToList();
                    if (invalidLines.Any())
                    {
                        throw new ValidationException(
                            $"Cannot update OrderLines. Parcel {parcel.ParcelNo} contains OrderLines that would become invalid: {string.Join(", ", invalidLines)}");
                    }
                }
                shipment.OrderLines = new List<string>(dto.OrderLines);
            }

            var response = MapToShipmentResponse(shipment);
            await _webSocketManager.BroadcastAsync(GetAllShipments(), "shipments");
            return response;
        }

        public async Task<bool> DeleteShipment(string orderNo)
        {
            var shipment = _shipments.FirstOrDefault(s => s.OrderNo == orderNo);
            if (shipment == null) return false;

            var result = _shipments.Remove(shipment);
            if (result)
            {
                await _webSocketManager.BroadcastAsync(GetAllShipments(), "shipments");
            }
            return result;
        }

        public ShipmentResponseDto? GetShipmentByOrderNo(string orderNo)
        {
            var shipment = _shipments.FirstOrDefault(s => s.OrderNo == orderNo);
            return shipment != null ? MapToShipmentResponse(shipment) : null;
        }

        public List<ShipmentResponseDto> GetAllShipments()
        {
            return _shipments.Select(MapToShipmentResponse).ToList();
        }

        public async Task<ParcelResponseDto?> CreateParcel(CreateParcelDto dto)
        {
            var shipment = _shipments.FirstOrDefault(s => s.OrderNo == dto.OrderNo);
            if (shipment == null)
            {
                throw new ValidationException($"Shipment with OrderNo '{dto.OrderNo}' not found");
            }

            var validation = ShipmentValidators.ValidateCreateParcel(dto, shipment.OrderLines);
            if (!validation.IsValid)
            {
                throw new ValidationException(validation.ErrorMessage ?? "Validation failed");
            }

            var parcelNo = shipment.Parcels.Count > 0
                ? shipment.Parcels.Max(p => p.ParcelNo) + 1
                : 1;

            var parcel = new Parcel
            {
                IdPRC = GenerateId(),
                IdSHP = shipment.IdSHP,
                ParcelNo = parcelNo,
                ParcelWeight = dto.ParcelWeight,
                OrderNo = dto.OrderNo,
                OrderLines = new List<string>(dto.OrderLines)
            };

            shipment.Parcels.Add(parcel);
            shipment.ParcelCount = shipment.Parcels.Count;

            var response = MapToParcelResponse(parcel);
            await _webSocketManager.BroadcastAsync(GetAllShipments(), "shipments");
            return response;
        }

        public async Task<ParcelResponseDto?> UpdateParcel(string orderNo, int parcelNo, UpdateParcelDto dto)
        {
            var shipment = _shipments.FirstOrDefault(s => s.OrderNo == orderNo);
            if (shipment == null) return null;

            var parcel = shipment.Parcels.FirstOrDefault(p => p.ParcelNo == parcelNo);
            if (parcel == null) return null;

            var validation = ShipmentValidators.ValidateUpdateParcel(dto, shipment.OrderLines);
            if (!validation.IsValid)
            {
                throw new ValidationException(validation.ErrorMessage ?? "Validation failed");
            }

            if (dto.ParcelWeight.HasValue)
                parcel.ParcelWeight = dto.ParcelWeight.Value;

            if (dto.OrderLines != null)
                parcel.OrderLines = new List<string>(dto.OrderLines);

            var response = MapToParcelResponse(parcel);
            await _webSocketManager.BroadcastAsync(GetAllShipments(), "shipments");
            return response;
        }

        public async Task<bool> DeleteParcel(string orderNo, int parcelNo)
        {
            var shipment = _shipments.FirstOrDefault(s => s.OrderNo == orderNo);
            if (shipment == null) return false;

            var parcel = shipment.Parcels.FirstOrDefault(p => p.ParcelNo == parcelNo);
            if (parcel == null) return false;

            var removed = shipment.Parcels.Remove(parcel);
            if (removed)
            {
                shipment.ParcelCount = shipment.Parcels.Count;
                await _webSocketManager.BroadcastAsync(GetAllShipments(), "shipments");
            }
            return removed;
        }

        public List<ParcelResponseDto> GetParcelsByShipment(string orderNo)
        {
            var shipment = _shipments.FirstOrDefault(s => s.OrderNo == orderNo);
            return shipment?.Parcels.Select(MapToParcelResponse).ToList() ?? new List<ParcelResponseDto>();
        }

        private ShipmentResponseDto MapToShipmentResponse(Shipment shipment)
        {
            return new ShipmentResponseDto
            {
                OrderNo = shipment.OrderNo,
                ParcelCount = shipment.ParcelCount,
                CreatedDate = shipment.CreatedDate,
                CodeCar = shipment.CodeCar,
                CodeSen = shipment.CodeSen,
                OrderLines = new List<string>(shipment.OrderLines),
                Parcels = shipment.Parcels.Select(MapToParcelResponse).ToList()
            };
        }

        private ParcelResponseDto MapToParcelResponse(Parcel parcel)
        {
            return new ParcelResponseDto
            {
                ParcelNo = parcel.ParcelNo,
                ParcelWeight = parcel.ParcelWeight,
                OrderNo = parcel.OrderNo ?? string.Empty,
                OrderLines = new List<string>(parcel.OrderLines)
            };
        }
    }

    public class ValidationException : Exception
    {
        public ValidationException(string message) : base(message) { }
    }
}