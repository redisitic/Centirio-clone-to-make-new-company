using System.Text.RegularExpressions;
using ShipmentAPI.Models;

namespace ShipmentAPI.Validators
{
    public static class ShipmentValidators
    {
        public static bool IsValidCodeCar(string? input)
        {
            if (string.IsNullOrEmpty(input)) return false;
            return Regex.IsMatch(input, @"^(s2|std)\.[a-zA-Z0-9-]+\.[a-zA-Z0-9-]+$");
        }

        public static bool IsValidCodeSen(string? input)
        {
            if (string.IsNullOrEmpty(input)) return false;
            return Regex.IsMatch(input, @"^[a-zA-Z0-9]+@(?:[a-zA-Z0-9]+\.)*[a-zA-Z0-9]+\.[a-zA-Z]{2,}$");
        }

        public static bool IsValidId(string? input)
        {
            return !string.IsNullOrEmpty(input) && Regex.IsMatch(input, @"^\d{8}$");
        }

        public static ValidationResult ValidateCreateShipment(CreateShipmentDto dto)
        {
            if (string.IsNullOrWhiteSpace(dto.OrderNo))
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "OrderNo is required"
                };
            }

            if (!IsValidCodeCar(dto.CodeCar))
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Invalid CodeCar format. Expected format: s2/std.name.domain (e.g., std.fedexws.com or s2.gupta.in)"
                };
            }

            if (!IsValidCodeSen(dto.CodeSen))
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Invalid CodeSen format. Expected format: Customer@site.country (e.g., ReTail@newark.us or Lekmer@schenker.gbg.se)"
                };
            }

            if (dto.CreatedDate == null)
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "CreatedDate is required"
                };
            }

            if (dto.OrderLines == null || dto.OrderLines.Count == 0)
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "At least one OrderLine is required"
                };
            }

            // Check for duplicate order lines
            if (dto.OrderLines.Count != dto.OrderLines.Distinct().Count())
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Duplicate OrderLines are not allowed"
                };
            }

            return new ValidationResult { IsValid = true };
        }

        public static ValidationResult ValidateUpdateShipment(UpdateShipmentDto dto)
        {
            if (dto.CodeCar != null && !IsValidCodeCar(dto.CodeCar))
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Invalid CodeCar format. Expected format: s2/std.name.domain"
                };
            }

            if (dto.CodeSen != null && !IsValidCodeSen(dto.CodeSen))
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Invalid CodeSen format. Expected format: Customer@site.country"
                };
            }

            if (dto.OrderLines != null && dto.OrderLines.Count != dto.OrderLines.Distinct().Count())
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Duplicate OrderLines are not allowed"
                };
            }

            return new ValidationResult { IsValid = true };
        }

        public static ValidationResult ValidateCreateParcel(CreateParcelDto dto, List<string> validOrderLines)
        {
            if (string.IsNullOrWhiteSpace(dto.OrderNo))
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "OrderNo is required"
                };
            }

            if (dto.ParcelWeight <= 0)
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "ParcelWeight must be greater than 0"
                };
            }

            if (dto.OrderLines == null || dto.OrderLines.Count == 0)
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "At least one OrderLine is required for the parcel"
                };
            }

            if (dto.OrderLines.Count != dto.OrderLines.Distinct().Count())
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "Duplicate OrderLines are not allowed in the same parcel"
                };
            }

            var invalidLines = dto.OrderLines.Where(ol => !validOrderLines.Contains(ol)).ToList();
            if (invalidLines.Any())
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = $"Invalid OrderLines: {string.Join(", ", invalidLines)}. Valid OrderLines are: {string.Join(", ", validOrderLines)}"
                };
            }

            return new ValidationResult { IsValid = true };
        }

        public static ValidationResult ValidateUpdateParcel(UpdateParcelDto dto, List<string> validOrderLines)
        {
            if (dto.ParcelWeight.HasValue && dto.ParcelWeight <= 0)
            {
                return new ValidationResult
                {
                    IsValid = false,
                    ErrorMessage = "ParcelWeight must be greater than 0"
                };
            }

            if (dto.OrderLines != null)
            {
                if (dto.OrderLines.Count == 0)
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "At least one OrderLine is required for the parcel"
                    };
                }

                if (dto.OrderLines.Count != dto.OrderLines.Distinct().Count())
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = "Duplicate OrderLines are not allowed in the same parcel"
                    };
                }

                var invalidLines = dto.OrderLines.Where(ol => !validOrderLines.Contains(ol)).ToList();
                if (invalidLines.Any())
                {
                    return new ValidationResult
                    {
                        IsValid = false,
                        ErrorMessage = $"Invalid OrderLines: {string.Join(", ", invalidLines)}. Valid OrderLines are: {string.Join(", ", validOrderLines)}"
                    };
                }
            }

            return new ValidationResult { IsValid = true };
        }
    }
}