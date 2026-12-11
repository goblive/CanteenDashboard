using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace CanteenDashboard.Data.Entities;

// 设备实体，所属食堂和档口与设备状态保存在同一行。
[Table("CANTEEN_DEVICE")]
public class CanteenDevice : BusinessRow
{
    // 设备在 B 网中的唯一编号，作为设备表主键。
    [Key]
    [Column("deviceId", TypeName = "nvarchar(64)", Order = 1)]
    public string DeviceId { get; set; } = string.Empty;

    // 设备对外显示的编号，设备列表可以按它搜索。
    [Column("deviceNum", TypeName = "nvarchar(64)", Order = 2)]
    public string? DeviceNum { get; set; }

    // 设备名称，供页面显示和按名称搜索。
    [Column("deviceName", TypeName = "nvarchar(256)", Order = 3)]
    public string? DeviceName { get; set; }

    // B 网返回的设备类型。
    [Column("deviceType", TypeName = "nvarchar(64)", Order = 4)]
    public string? DeviceType { get; set; }

    // 采集到的通讯状态。1 为在线，2 为离线。
    [Column("onlineState", TypeName = "int", Order = 5)]
    public int? OnlineState { get; set; }

    // 设备状态采集时间，用来判断这次状态是否仍有效。
    [Column("sampledAt", TypeName = "datetime2(0)", Order = 6)]
    public DateTime? SampledAt { get; set; }

    // 设备所属食堂或超市的编号。
    [Column("canteenId", TypeName = "nvarchar(64)", Order = 7)]
    public string? CanteenId { get; set; }

    // 设备所属食堂或超市的名称。
    [Column("canteenName", TypeName = "nvarchar(256)", Order = 8)]
    public string? CanteenName { get; set; }

    // 设备所属档口编号，设备无所属档口时为空。
    [Column("stallId", TypeName = "nvarchar(64)", Order = 9)]
    public string? ShopstallId { get; set; }

    // 设备所属档口名称，超市设备可留空。
    [Column("stallName", TypeName = "nvarchar(256)", Order = 10)]
    public string? ShopstallName { get; set; }
}
