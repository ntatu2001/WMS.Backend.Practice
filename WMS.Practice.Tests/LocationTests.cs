using System.Net;

namespace WMS.Practice.Tests;

[Collection("api")]
public class LocationTests
{
    private readonly ApiFixture _api;
    public LocationTests(ApiFixture api) => _api = api;

    private Task<ApiResult> Get(string url) => _api.GetAsync("WarehouseAPI/InventoryReport/" + url);

    [PostgresFact]
    public async Task SearchLocations_returns_every_location_ordered_by_id()
    {
        var r = await Get("SearchLocations?warehouseId=WH1&limit=50");
        Assert.Equal(new[] { "A.1.1", "A.1.1.1", "A.1.10", "B.1.1", "B.1.2", "B.1.3", "B.1.4" }, r.Column("locationId"));
        Assert.Equal(7, r.Json.GetProperty("totalMatched").GetInt32());
    }

    [PostgresFact]
    public async Task Fill_rate_boundaries_94_9_95_0_and_over_100_give_occupied_full_and_over_capacity()
    {
        var r = await Get("SearchLocations?warehouseId=WH1&limit=50");

        var below = r.Row("locationId", "A.1.1");
        Assert.Equal(94.9, below.GetProperty("fillRatePercent").GetDouble());
        Assert.Equal("occupied", below.GetProperty("status").GetString());

        var exact = r.Row("locationId", "A.1.10");
        Assert.Equal(95.0, exact.GetProperty("fillRatePercent").GetDouble());
        Assert.Equal("full", exact.GetProperty("status").GetString());

        var over = r.Row("locationId", "B.1.1");
        Assert.Equal(105.0, over.GetProperty("fillRatePercent").GetDouble());
        Assert.Equal("full", over.GetProperty("status").GetString());
        Assert.Equal(1000, over.GetProperty("maxVolume").GetDouble());

        Assert.Equal(new[] { "B.1.1" }, (await Get("SearchLocations?problem=over_capacity")).Column("locationId"));
    }

    [PostgresFact]
    public async Task A_location_without_dimensions_has_no_fill_rate_and_is_a_missing_dimensions_problem()
    {
        var r = await Get("SearchLocations?problem=missing_dimensions");
        Assert.Equal(new[] { "B.1.2" }, r.Column("locationId"));
        Assert.Equal(JsonValueKindNull, r.Rows[0].GetProperty("fillRatePercent").ValueKind);
        Assert.Equal(JsonValueKindNull, r.Rows[0].GetProperty("maxVolume").ValueKind);
        Assert.Equal("occupied", r.Rows[0].GetProperty("status").GetString());
    }

    private const System.Text.Json.JsonValueKind JsonValueKindNull = System.Text.Json.JsonValueKind.Null;

    [PostgresFact]
    public async Task A_material_without_PacketSize_is_counted_in_sublotsWithoutVolume()
    {
        var r = await Get("SearchLocations?locationPrefix=B.1.3");
        var row = r.Rows[0];
        Assert.Equal(1, row.GetProperty("sublotsWithoutVolume").GetInt32());
        Assert.Equal(0, row.GetProperty("fillRatePercent").GetDouble()); // a lower bound
        Assert.Equal(0, (await Get("SearchLocations?locationPrefix=A.1.1")).Rows[0].GetProperty("sublotsWithoutVolume").GetInt32());
    }

    [PostgresFact]
    public async Task Location_prefix_matches_the_location_and_its_children_but_not_A_1_10()
    {
        var r = await Get("SearchLocations?locationPrefix=A.1.1");
        Assert.Equal(new[] { "A.1.1", "A.1.1.1" }, r.Column("locationId"));

        var lower = await Get("SearchLocations?locationPrefix=a.1");
        Assert.Equal(new[] { "A.1.1", "A.1.1.1", "A.1.10" }, lower.Column("locationId"));

        // an unknown prefix is 404, a known zone with no matching row (filters) is an empty 200
        Assert.Equal(HttpStatusCode.NotFound, (await Get("SearchLocations?locationPrefix=Z")).Status);
        Assert.Empty((await Get("SearchLocations?locationPrefix=B.1.4&status=full")).RowList);
    }

    [PostgresFact]
    public async Task SearchLocations_filters_by_status_rate_and_lots()
    {
        Assert.Equal(new[] { "A.1.1.1", "B.1.4" }, (await Get("SearchLocations?status=empty")).Column("locationId"));
        Assert.Equal(new[] { "A.1.10", "B.1.1" }, (await Get("SearchLocations?status=full")).Column("locationId"));
        Assert.Equal(new[] { "A.1.10", "B.1.1" }, (await Get("SearchLocations?minRate=95")).Column("locationId"));
        Assert.Equal(new[] { "A.1.1" }, (await Get("SearchLocations?minRate=90&maxRate=94.95")).Column("locationId"));
        Assert.Equal(5, (await Get("SearchLocations?minLots=1")).Json.GetProperty("totalMatched").GetInt32());
    }

    [PostgresFact]
    public async Task SearchLocations_limit_truncates_but_reports_the_total()
    {
        var r = await Get("SearchLocations?limit=3");
        Assert.True(r.Json.GetProperty("truncated").GetBoolean());
        Assert.Equal(7, r.Json.GetProperty("totalMatched").GetInt32());
        Assert.Equal(3, r.Rows.GetArrayLength());
    }

    [PostgresTheory]
    [InlineData("SearchLocations?status=half", "status")]
    [InlineData("SearchLocations?problem=broken", "problem")]
    [InlineData("SearchLocations?minRate=-1", "minRate")]
    [InlineData("SearchLocations?minLots=0", "minLots")]
    [InlineData("SearchLocations?limit=0", "limit")]
    public async Task SearchLocations_invalid_parameters_are_400_and_name_the_parameter(string url, string parameter)
    {
        var r = await Get(url);
        Assert.Equal(HttpStatusCode.BadRequest, r.Status);
        Assert.Contains(parameter, r.Body);
    }

    [PostgresFact]
    public async Task WarehouseSummary_counts_locations_by_status_and_computes_the_fill_rate()
    {
        var r = await Get("WarehouseSummary");
        Assert.Equal(new[] { "WH1", "WH2" }, r.Column("warehouseId"));

        var wh1 = r.Row("warehouseId", "WH1");
        Assert.Equal("Main Warehouse", wh1.GetProperty("warehouseName").GetString());
        Assert.Equal(7, wh1.GetProperty("locationCount").GetInt32());
        Assert.Equal(2, wh1.GetProperty("emptyLocations").GetInt32());
        Assert.Equal(3, wh1.GetProperty("occupiedLocations").GetInt32());
        Assert.Equal(2, wh1.GetProperty("fullLocations").GetInt32());
        Assert.Equal(1, wh1.GetProperty("locationsWithoutDimensions").GetInt32());
        // used 949 + 950 + 1050 over six locations of 1000 each (B.1.2 has no dimensions)
        Assert.Equal(49.15, wh1.GetProperty("fillRatePercent").GetDouble());
        Assert.Equal(5, wh1.GetProperty("lotCount").GetInt32());     // L6 has 0 stock
        Assert.Equal(3, wh1.GetProperty("materialCount").GetInt32());
    }

    [PostgresFact]
    public async Task WarehouseSummary_includes_warehouses_without_locations_with_zeros()
    {
        var r = await Get("WarehouseSummary?warehouseId=wh2");
        var wh2 = r.Rows[0];
        Assert.Equal("WH2", wh2.GetProperty("warehouseId").GetString());
        Assert.Equal(0, wh2.GetProperty("locationCount").GetInt32());
        Assert.Equal(0, wh2.GetProperty("lotCount").GetInt32());
        Assert.Equal(JsonValueKindNull, wh2.GetProperty("fillRatePercent").ValueKind);
    }
}
