namespace Game.View.Tft
{
    /// <summary>
    /// Tên game, một chỗ duy nhất. Chốt 2026-11-03: <b>Pixel Beast Tactics</b>.
    /// <para>
    /// KHÔNG dịch theo ngôn ngữ: đây là tên riêng, Play dùng cùng một tiêu đề cho cả trang tiếng Việt và
    /// tiếng Anh, và báo cáo đồ án cũng gọi game bằng tên này. Tên cũ "ĐẤU TRƯỜNG CHIẾN THUẬT" là tên tiếng
    /// Việt chính thức của Teamfight Tactics do Riot Games đặt, nên dùng làm tên ứng dụng sẽ vi phạm chính
    /// sách Impersonation của Google Play – xem <c>Docs/store/listing-vi.md</c>.
    /// </para>
    /// <para>
    /// Tên gói <c>com.sonnn.pixelbeasttactics</c> phải khớp với giá trị này và <b>không đổi được</b> sau lần
    /// upload đầu tiên lên Play. <c>ProjectSettings</c> (productName, applicationIdentifier) thuộc làn VIEW –
    /// xem mục ngày 2026-11-03 trong <c>HANDOFF.md</c>.
    /// </para>
    /// </summary>
    public static class GameTitle
    {
        /// <summary>Tên hiển thị trên màn khởi động và trang chủ (chữ in, như thiết kế tiêu đề).</summary>
        public const string Display = "PIXEL BEAST TACTICS";

        /// <summary>Tên viết thường-hoa chuẩn, dùng cho văn bản trong câu và tiêu đề cửa hàng.</summary>
        public const string Proper = "Pixel Beast Tactics";

        /// <summary>Tên gói Android. Phải khớp <c>applicationIdentifier</c> của ProjectSettings.</summary>
        public const string PackageName = "com.sonnn.pixelbeasttactics";
    }
}
