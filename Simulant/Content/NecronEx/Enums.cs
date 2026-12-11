namespace Simulant.Content.NecronEx
{
    /// <summary>
    /// 極 永恆黑暗殲滅戰的技能編號（繁中服分支新增）。
    /// 編號與繁中譯名取自使用者提供的 ACT 記錄檔（2026-12-10，區域 1296）。
    /// </summary>
    internal enum ActionId : uint
    {
        /// <summary>首領普攻，沒有讀條時約每 3 秒一次。</summary>
        普攻 = 0xAE47,
        /// <summary>青藍衝擊的讀條（讀條列顯示 5.7 秒，首領對自己施放）。</summary>
        青藍衝擊_讀條 = 0xAE30,
        /// <summary>青藍衝擊的扇形傷害，兩段都是這個編號。</summary>
        青藍衝擊_扇形 = 0xAE31,
        /// <summary>青藍衝擊第二段之前首領自己的動作。</summary>
        青藍衝擊_第二段動作 = 0xAE32,

        /// <summary>死之恐懼的讀條與全體傷害（讀條列顯示 4.7 秒）。</summary>
        死之恐懼 = 0xAE06,
        /// <summary>死之恐懼：觸手出現位置的圓形範圍（半徑 3，讀條列顯示 2.7 秒）。</summary>
        死之恐懼_圓 = 0xAE07,
        /// <summary>觸手朝最近的人放的直線（長 24、寬 6，沒有讀條）。</summary>
        壓潰_引導 = 0xAE08,

        /// <summary>暗黑死腕的讀條（讀條列顯示 4.7 秒）：之後的半場刀打東側三分之二，西側三分之一安全。</summary>
        暗黑死腕_西側安全 = 0xAE09,
        /// <summary>暗黑死腕的讀條：之後的半場刀打西側三分之二，東側三分之一安全。</summary>
        暗黑死腕_東側安全 = 0xAE0A,
        /// <summary>暗黑死腕的兩翼：東西兩條直條（各長 100、寬 12，讀條列顯示 5.7 秒），中間安全。</summary>
        暗黑死腕_兩翼 = 0xAE44,
        /// <summary>暗氣流：三分之二的半場刀（長 100、寬 24，讀條列顯示 0.7 秒）。</summary>
        暗氣流 = 0xAE0B,

        /// <summary>死亡警告的讀條與辣尾（讀條列顯示 4.7 秒，中間寬 12 的直條）：之後四隻觸手朝東放直線，東側只剩一排安全。</summary>
        死亡警告_東側四線 = 0xAE15,
        /// <summary>死亡警告：之後四隻觸手朝西放直線，西側只剩一排安全。</summary>
        死亡警告_西側四線 = 0xAE16,
        /// <summary>場中觸手的橫向直線（長 24、寬 6，讀條列顯示 2.7 秒）。</summary>
        壓潰_場中 = 0xAE17,
        /// <summary>黑暗一擊的讀條（讀條列顯示 3.7 秒）。</summary>
        黑暗一擊_讀條 = 0xAE39,
        /// <summary>黑暗一擊：以每個人為中心、半徑 10 的分散大圈。</summary>
        黑暗一擊_大圈 = 0xAE3A,
    }

    /// <summary>狀態編號，取自同一份 ACT 記錄檔。</summary>
    internal enum StatusId : ushort
    {
        /// <summary>機制附帶的短時間易傷（青藍衝擊為 4.96 秒）。</summary>
        魔法受傷加重 = 0xB7D,
        /// <summary>觸手直線附帶的短時間易傷（0.96 秒）。</summary>
        物理受傷加重 = 0xB7C,
        /// <summary>記錄檔中由首領附加、持續 60 秒的易傷；本模擬用作非致命失誤的處罰。</summary>
        受傷加重 = 0x6FD,
        /// <summary>站在場中紫色區域時的持續傷害（記錄檔中為 15 秒）。</summary>
        持續傷害 = 0x1035,
    }
}
