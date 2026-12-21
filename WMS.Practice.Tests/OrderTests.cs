using System.Net;

namespace WMS.Practice.Tests;

[Collection("api")]
public class OrderTests
{
    private readonly ApiFixture _api;
    public OrderTests(ApiFixture api) => _api = api;

    private Task<ApiResult> Get(string url) => _api.GetAsync("WarehouseAPI/InventoryReport/" + url);

    [PostgresFact]
    public async Task SearchOrders_lists_receipts_newest_first_with_names()
    {
        var r = await Get("SearchOrders?kind=receipt");
        Assert.Equal(new[] { "R3", "R2", "R1" }, r.Column("orderId"));
        var row = r.Rows[0];
        Assert.Equal("Pending", row.GetProperty("status").GetString());
        Assert.Equal("Acme Supply", row.GetProperty("partner").GetString());
        Assert.Equal("Main Warehouse", row.GetProperty("warehouse").GetString());
        Assert.Equal("Alice", row.GetProperty("employee").GetString());
    }

    [PostgresFact]
    public async Task SearchOrders_lists_an_order_once_even_when_several_entries_match()
    {
        // R1 has two entries and both purchase orders start with PO-1
        var r = await Get("SearchOrders?kind=receipt&purchaseOrder=po-1");
        Assert.Equal(new[] { "R1" }, r.Column("orderId"));
        Assert.Equal(1, r.Json.GetProperty("totalMatched").GetInt32());
    }

    [PostgresFact]
    public async Task SearchOrders_filters_receipts_by_material_lot_status_partner_and_dates()
    {
        Assert.Equal(new[] { "R1" }, (await Get("SearchOrders?kind=receipt&material=bolt")).Column("orderId"));
        Assert.Equal(new[] { "R2", "R1" }, (await Get("SearchOrders?kind=receipt&material=steel")).Column("orderId"));
        Assert.Equal(new[] { "R1" }, (await Get("SearchOrders?kind=receipt&lotNumber=L1")).Column("orderId"));
        Assert.Equal(new[] { "R3" }, (await Get("SearchOrders?kind=receipt&status=Pending")).Column("orderId"));
        // status is repeatable: Pending or Done, from R1's date, partner matched case-insensitively
        Assert.Equal(new[] { "R3", "R2", "R1" }, (await Get("SearchOrders?kind=receipt&status=Pending&status=Done&partner=ACME&from=2026-11-05&to=2026-12-31")).Column("orderId"));
        Assert.Equal(new[] { "R2", "R1" }, (await Get("SearchOrders?kind=receipt&status=Done")).Column("orderId"));
        // 'to' is inclusive for the whole day: R2 was at 09:00 on 2026-11-20
        Assert.Equal(new[] { "R2" }, (await Get("SearchOrders?kind=receipt&from=2026-11-20&to=2026-11-20")).Column("orderId"));
    }

    [PostgresFact]
    public async Task SearchOrders_for_issues_matches_the_lot_through_IssueLots()
    {
        var r = await Get("SearchOrders?kind=issue&lotNumber=L4");
        Assert.Equal(new[] { "I2" }, r.Column("orderId"));
        Assert.Equal("Beta Customer", r.Rows[0].GetProperty("partner").GetString());
    }

    [PostgresFact]
    public async Task SearchOrders_wildcards_typed_by_the_caller_are_matched_literally()
    {
        Assert.Empty((await Get("SearchOrders?kind=receipt&orderId=%25")).RowList); // "%" is not a wildcard
        Assert.Empty((await Get("SearchOrders?kind=receipt&orderId=R_")).RowList);  // nor is "_"
    }

    [PostgresTheory]
    [InlineData("SearchOrders", "kind")]
    [InlineData("SearchOrders?kind=transfer", "kind")]
    [InlineData("SearchOrders?kind=receipt&status=Bogus", "status")]
    [InlineData("OrderStatistics?kind=receipt", "groupBy")]
    [InlineData("OrderStatistics?kind=receipt&groupBy=color", "groupBy")]
    [InlineData("MovementReport?to=2026-11-30", "from")]
    [InlineData("MovementReport?from=2026-11-30", "to")]
    [InlineData("MovementReport?from=2026-12-01&to=2026-11-30", "from")]
    [InlineData("MovementReport?from=not-a-date&to=2026-11-30", "from")]
    [InlineData("MovementReport?from=2026-11-01&to=2026-11-30&groupBy=color", "groupBy")]
    [InlineData("SearchStockTakes?reason=Bored", "reason")]
    [InlineData("SearchStockTakes?type=Weekly", "type")]
    [InlineData("SearchStockTakes?status=Bogus", "status")]
    [InlineData("LocationHistory", "locationId")]
    public async Task Invalid_parameters_are_400_and_name_the_parameter(string url, string parameter)
    {
        var r = await Get(url);
        Assert.Equal(HttpStatusCode.BadRequest, r.Status);
        Assert.Contains(parameter, r.Body);
    }

    [PostgresFact]
    public async Task OrderStatistics_counts_orders_without_lines_in_orderTotals_but_not_in_rows()
    {
        var r = await Get("OrderStatistics?kind=receipt&groupBy=status");
        Assert.Equal("received quantity", r.Json.GetProperty("totalQuantityMeans").GetString());

        var totals = r.Json.GetProperty("orderTotals").EnumerateArray().ToDictionary(
            t => t.GetProperty("status").GetString()!, t => t.GetProperty("orderCount").GetInt32());
        Assert.Equal(2, totals["Done"]);
        Assert.Equal(1, totals["Pending"]); // R3 has no entries

        Assert.DoesNotContain("Pending", r.Column("status"));
    }

    [PostgresFact]
    public async Task OrderStatistics_groups_by_material_and_unit_and_counts_each_order_once_per_material()
    {
        var r = await Get("OrderStatistics?kind=receipt&groupBy=status");
        var steel = r.RowWhere(("status", "Done"), ("materialId", "M1"));
        Assert.Equal(29500, steel.GetProperty("totalQuantity").GetDouble());
        Assert.Equal(2, steel.GetProperty("orderCount").GetInt32());
        Assert.Equal("kg", steel.GetProperty("unit").GetString());

        var bolt = r.RowWhere(("status", "Done"), ("materialId", "M2"));
        Assert.Equal(500, bolt.GetProperty("totalQuantity").GetDouble());
        Assert.Equal("pcs", bolt.GetProperty("unit").GetString());
        // per-material counts add up to 3, but only 2 distinct orders are Done: orderTotals is the truth
        Assert.Equal(3, r.RowList.Where(x => x.GetProperty("status").GetString() == "Done").Sum(x => x.GetProperty("orderCount").GetInt32()));
        // sorted by totalQuantity descending
        Assert.Equal("M1", r.Rows[0].GetProperty("materialId").GetString());
    }

    [PostgresFact]
    public async Task OrderStatistics_by_material_has_no_key_field_and_one_order_total()
    {
        var r = await Get("OrderStatistics?kind=receipt&groupBy=material");
        Assert.False(r.Rows[0].TryGetProperty("status", out _));
        var totals = r.Json.GetProperty("orderTotals");
        Assert.Equal(1, totals.GetArrayLength());
        Assert.Equal(3, totals[0].GetProperty("orderCount").GetInt32());
    }

    [PostgresFact]
    public async Task OrderStatistics_by_month_and_partner()
    {
        var byMonth = await Get("OrderStatistics?kind=receipt&groupBy=month");
        var totals = byMonth.Json.GetProperty("orderTotals").EnumerateArray()
            .ToDictionary(t => t.GetProperty("month").GetString()!, t => t.GetProperty("orderCount").GetInt32());
        Assert.Equal(2, totals["2026-11"]);
        Assert.Equal(1, totals["2026-12"]);

        var issues = await Get("OrderStatistics?kind=issue&groupBy=partner");
        Assert.Equal("requested issue quantity", issues.Json.GetProperty("totalQuantityMeans").GetString());
        Assert.Equal(2, issues.Json.GetProperty("orderTotals")[0].GetProperty("orderCount").GetInt32());
        Assert.Equal(100, issues.RowWhere(("partner", "Beta Customer"), ("materialId", "M1")).GetProperty("totalQuantity").GetDouble());
    }

    [PostgresFact]
    public async Task OrderStatistics_applies_the_same_filters_to_both_queries()
    {
        var r = await Get("OrderStatistics?kind=receipt&groupBy=status&status=Pending");
        Assert.Empty(r.RowList);
        Assert.Equal(1, r.Json.GetProperty("orderTotals")[0].GetProperty("orderCount").GetInt32());
    }
}
