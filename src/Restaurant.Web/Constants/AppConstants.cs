namespace Restaurant.Web.Constants;

public static class AppConstants
{
    // Restaurant Brand Configuration
    public const string RestaurantName = "Pizza Conner";
    public const string RestaurantSubtitle = "Hệ thống Quản lý Nhà hàng & POS";
    public const string RestaurantHotline = "1900 6868";
    public const string RestaurantAddress = "123 Phố Ẩm Thực, Quận 1, TP. Hồ Chí Minh";
    public const string Address = RestaurantAddress;
    public const string Hotline = RestaurantHotline;
    public const string CurrencySymbol = "đ";
    public const string DefaultLogoPath = "/logo_icon.png";

    // Dynamic Store Info (Updated from DB Settings API, with AppConstants fallbacks)
    public static class StoreInfo
    {
        public static string Name { get; set; } = RestaurantName;
        public static string Address { get; set; } = RestaurantAddress;
        public static string Hotline { get; set; } = RestaurantHotline;
        public static string CurrencySymbol { get; set; } = AppConstants.CurrencySymbol;

        public static void Update(string? name, string? address, string? phone)
        {
            if (!string.IsNullOrWhiteSpace(name)) Name = name;
            if (!string.IsNullOrWhiteSpace(address)) Address = address;
            if (!string.IsNullOrWhiteSpace(phone)) Hotline = phone;
        }
    }

    // Floorplan Map Base Dimensions
    public const double MapCanvasWidth = 1240.0;
    public const double MapCanvasHeight = 720.0;
    public const int MapGridSnapSize = 20;

    // Route Constants
    public static class Routes
    {
        public const string AdminDashboard = "/admin/dashboard";
        public const string AdminCategories = "/admin/categories";
        public const string AdminMenuItems = "/admin/menu-items";
        public const string AdminCombos = "/admin/menu/combos";
        public const string AdminModifiers = "/admin/modifiers";
        public const string AdminRecipes = "/admin/recipes";
        public const string AdminOrders = "/admin/orders";
        public const string AdminAreas = "/admin/areas";
        public const string AdminTables = "/admin/tables";
        public const string AdminShifts = "/admin/shifts";
        public const string AdminStaff = "/admin/staff";
        public const string AdminApprovals = "/admin/approvals";
        public const string AdminReconciliation = "/admin/reconciliation";
        public const string AdminMaterials = "/admin/materials";
        public const string AdminSuppliers = "/admin/suppliers";
        public const string AdminGoodsReceipts = "/admin/goods-receipts";
        public const string AdminStocktakes = "/admin/stocktakes";
        public const string AdminCustomers = "/admin/customers";
        public const string AdminVouchers = "/admin/vouchers";

        public const string PosTables = "/pos/tables";
        public const string PosOrder = "/pos/order";
        public const string PosCashierTools = "/pos/cashier-tools";
        public const string PosTakeaway = "/pos/takeaway";
        public const string Kds = "/kds";
        public const string Login = "/admin/login";
        public const string Logout = "/Account/Logout";
    }

    // Table Status Display Helpers
    public static class TableDisplay
    {
        public static string GetStatusBadgeClass(int status, bool isActive = true)
        {
            if (!isActive)
            {
                return "table-status-inactive bg-slate-100 text-slate-500 border-2 border-slate-300 opacity-60";
            }

            return status switch
            {
                0 => "table-status-available bg-white text-slate-800 border-2 border-[#C4C9B3] hover:border-emerald-600 shadow-xs", // Trống (Available)
                1 => "table-status-occupied bg-rose-50 text-rose-800 border-2 border-rose-400 shadow-xs", // Có khách (Occupied)
                2 => "table-status-serving bg-emerald-50 text-emerald-800 border-2 border-emerald-500 shadow-xs", // Đang phục vụ (Serving)
                3 => "table-status-billing bg-amber-50 text-amber-900 border-2 border-amber-500 shadow-xs ring-2 ring-amber-400/50", // Chờ thanh toán (Billing)
                4 => "table-status-paid bg-blue-50 text-blue-800 border-2 border-blue-400 shadow-xs", // Đã thanh toán (Paid)
                _ => "table-status-available bg-white text-slate-800 border-2 border-[#C4C9B3] hover:border-emerald-600 shadow-xs"
            };
        }

        public static string GetStatusText(int status) => status switch
        {
            0 => "Trống",
            1 => "Có khách",
            2 => "Đang phục vụ",
            3 => "Chờ thanh toán",
            4 => "Đã thanh toán",
            _ => "Trống"
        };

        public static string GetShapeClass(int shape) => shape switch
        {
            0 => "rounded-full",
            _ => "rounded-2xl"
        };
    }
}
