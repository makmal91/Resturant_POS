namespace POSSystem.Application.Common.Constants;

public static class ModuleSettingKeys
{
    public const string Restaurant = "restaurant";
    public const string Medical = "medical";
    public const string Recipe = "recipe";
    public const string Product = "product";

    public static class RestaurantSettings
    {
        /// <summary>Master switch for restaurant/kitchen features.</summary>
        public const string IsRestaurantEnabled = "IsRestaurantEnabled";
        public const string EnableKitchenOrder = "EnableKitchenOrder";
        /// <summary>Alias — same setting as <see cref="EnableKitchenOrder"/>.</summary>
        public const string EnableKitchenFlow = EnableKitchenOrder;
        public const string EnableTableManagement = "EnableTableManagement";
        public const string EnableKotPrint = "EnableKotPrint";
        public const string EnableWaiter = "EnableWaiter";
        public const string EnableSplitBill = "EnableSplitBill";
        /// <summary>Print the KOT when Send to Kitchen is pressed (needs EnableKotPrint).</summary>
        public const string KotPrintOnSend = "KotPrintOnSend";
        /// <summary>On Pay, automatically send not-yet-sent kitchen items of takeaway/delivery orders.</summary>
        public const string KotAutoSendOnPay = "KotAutoSendOnPay";
        /// <summary>On Pay, print a KOT that has not been printed yet (needs EnableKotPrint).</summary>
        public const string KotPrintOnPay = "KotPrintOnPay";
        /// <summary>Open the receipt print dialog automatically after Pay.</summary>
        public const string AutoPrintReceipt = "AutoPrintReceipt";
        /// <summary>Takeaway/delivery (no table): a paid order stays on the kitchen screen until the kitchen marks it Ready.</summary>
        /// <summary>Print one KOT slip per kitchen section (Grill/Hot/Bar) instead of one combined slip.</summary>
        public const string KotSplitBySection = "KotSplitBySection";
        public const string CounterOrderStaysInKitchen = "CounterOrderStaysInKitchen";
    }

    public static class MedicalSettings
    {
        /// <summary>Master switch for medical/pharmacy stock features.</summary>
        public const string IsMedicalEnabled = "IsMedicalEnabled";
        public const string EnableBatchTracking = "EnableBatchTracking";
        public const string EnableExpiryTracking = "EnableExpiryTracking";
        public const string EnableMRP = "EnableMRP";
        public const string EnableCompany = "EnableCompany";
        public const string EnableGeneric = "EnableGeneric";
        public const string EnableBrand = "EnableBrand";
        public const string EnableRackLocation = "EnableRackLocation";
        /// <summary>When true, product create form shows opening stock section.</summary>
        public const string EnableOpeningStockOnProductCreate = "EnableOpeningStockOnProductCreate";
    }

    public static class RecipeSettings
    {
        public const string EnableRecipeManagement = "EnableRecipeManagement";
        /// <summary>Alias — same setting as <see cref="EnableRecipeManagement"/>.</summary>
        public const string EnableRecipe = EnableRecipeManagement;
        public const string AllowSaleWithoutRecipe = "AllowSaleWithoutRecipe";
        /// <summary>When validating recipe raw materials, allow sale if ingredient stock is short.</summary>
        public const string AllowNegativeStock = "AllowNegativeStock";
    }

    public static class ProductSettings
    {
        /// <summary>When true, multi-unit UI and unit selection are available across modules.</summary>
        public const string EnableMultiUnit = "EnableMultiUnit";
        /// <summary>When true, product variants UI and selectors are available across modules.</summary>
        public const string EnableVariants = "EnableVariants";
        /// <summary>When true, inventory/stock tracking is active; when false, simple billing mode.</summary>
        public const string EnableStockTracking = "EnableStockTracking";
        /// <summary>When true, the Packages / deals screen and package sales are available.</summary>
        public const string EnablePackages = "EnablePackages";
        /// <summary>When true, the Packing screen (raw materials -> packed product stock) is available.</summary>
        public const string EnablePacking = "EnablePacking";
        /// <summary>When true, product tax rates are applied to sales (item-wise). Off = no tax anywhere.</summary>
        public const string EnableTax = "EnableTax";
        /// <summary>When true, selling prices already include tax (tax is extracted, not added).</summary>
        public const string TaxInclusive = "TaxInclusive";
    }
}