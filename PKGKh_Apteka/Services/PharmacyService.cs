using System;
using PKGKh_Apteka.Models;

namespace PKGKh_Apteka.Services
{
    public class PharmacyService
    {
        private const decimal LoyaltyDiscountRate = 0.90m;
        private const decimal BenefitDiscountRate = 0.50m;
        private const decimal BagPrice = 15.00m;

        public decimal CalculateTotalCost(decimal unitPrice, int quantity, string discountType, bool withBag)
        {
            if (quantity <= 0)
            {
                throw new ValidationException("Количество упаковок должно быть больше нуля.");
            }

            if (unitPrice <= 0)
            {
                throw new ValidationException("Некорректная стоимость препарата.");
            }

            decimal subtotal = unitPrice * quantity;

            subtotal *= discountType switch
            {
                "LoyaltyCard" => LoyaltyDiscountRate,
                "BenefitPrescription" => BenefitDiscountRate,
                _ => 1.00m
            };

            if (withBag)
            {
                subtotal += BagPrice;
            }

            return Math.Round(subtotal, 2, MidpointRounding.AwayFromZero);
        }

        public void ValidateSaleRules(MedicineInfo medicine, int quantity, string? prescriptionNumber)
        {
            if (quantity <= 0)
            {
                throw new ValidationException("Укажите корректное количество упаковок (минимум 1).");
            }

            if (medicine.StockQuantity < quantity)
            {
                throw new ValidationException($"Недостаточно товара на складе. Доступно: {medicine.StockQuantity} уп.");
            }

            if (medicine.ExpiryDate.Date <= DateTime.Today)
            {
                throw new ValidationException("Продажа запрещена: истёк срок годности препарата.");
            }

            if (medicine.RequiresPrescription && string.IsNullOrWhiteSpace(prescriptionNumber))
            {
                throw new ValidationException("Препарат отпускается строго по рецепту! Введите номер рецептурного бланка.");
            }
        }

        public string GenerateReceiptCode()
        {
            return $"AP-{Random.Shared.Next(100000, 999999)}";
        }
    }
}
