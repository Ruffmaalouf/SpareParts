using SpareParts.Desktop.Wpf.ViewModels;
using SpareParts.Domain.Inventory;
using Xunit;

namespace SpareParts.ManagementTests;

public sealed class PartPageListTests
{
    [Fact]
    public async Task Show_more_adds_the_next_page_until_every_part_is_listed()
    {
        var api = new StubPartsApiClient { Search = request => Page(5, request) };
        var list = ListOf(api.SearchPartsAsync, pageSize: 2);

        await list.LoadAsync();
        Assert.Equal([1, 2], list.Items.Select(part => part.Id));
        Assert.Equal("Showing 2 of 5 part(s).", list.CountText);
        Assert.True(list.CanShowMore);

        list.ShowMoreCommand.Execute(null);
        list.ShowMoreCommand.Execute(null);
        Assert.Equal([1, 2, 3, 4, 5], list.Items.Select(part => part.Id));
        Assert.False(list.CanShowMore);

        list.ShowMoreCommand.Execute(null);
        Assert.Equal([1, 2, 3], api.SearchRequests.Select(request => request.Page));
    }

    [Fact]
    public async Task An_older_answer_never_replaces_a_newer_one()
    {
        var slow = new TaskCompletionSource<PartSearchResultDto>();
        var answers = new Queue<Task<PartSearchResultDto>>([slow.Task, Task.FromResult(Result(9))]);
        var list = ListOf(_ => answers.Dequeue(), pageSize: 10);

        var first = list.LoadAsync();
        Assert.True(await list.LoadAsync());
        slow.SetResult(Result(1));

        Assert.False(await first);
        Assert.Equal([9], list.Items.Select(part => part.Id));
        Assert.False(list.IsLoading);
    }

    [Fact]
    public async Task A_failure_of_a_replaced_search_is_not_reported()
    {
        var slow = new TaskCompletionSource<PartSearchResultDto>();
        var answers = new Queue<Task<PartSearchResultDto>>([slow.Task, Task.FromResult(Result(9))]);
        var list = ListOf(_ => answers.Dequeue(), pageSize: 10);

        var first = list.LoadAsync();
        await list.LoadAsync();
        slow.SetException(new InvalidOperationException("late"));

        Assert.False(await first);
    }

    [Fact]
    public async Task A_part_outside_the_page_is_asked_for_by_its_id()
    {
        var api = new StubPartsApiClient { Search = request => request.PartId is int id ? Result(id) : Result(1, 2) };
        var list = ListOf(api.SearchPartsAsync, pageSize: 10);
        await list.LoadAsync();

        Assert.Equal(40_000, (await list.ShowPartAsync(40_000))?.Id);
        Assert.Equal([40_000, 1, 2], list.Items.Select(part => part.Id));

        await list.ShowPartAsync(2);
        Assert.Equal(2, api.SearchRequests.Count);
    }

    [Fact]
    public void Typed_text_is_cut_to_what_the_server_accepts()
    {
        Assert.Equal("brake disc", PartPageList.ToQuery("  brake disc "));
        Assert.Equal(100, PartPageList.ToQuery(new string('x', 300)).Length);
        Assert.Empty(PartPageList.ToQuery(null));
    }

    private static PartPageList ListOf(Func<PartSearchRequest, Task<PartSearchResultDto>> search, int pageSize)
        => new(search, () => new PartSearchRequest(), pageSize, error => Assert.Fail(error.Message));

    private static PartSearchResultDto Page(int total, PartSearchRequest request) => new()
    {
        TotalCount = total,
        Items = Enumerable.Range(1, total)
            .Skip((request.Page - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(id => new PartSearchItemDto { Id = id })
            .ToArray()
    };

    private static PartSearchResultDto Result(params int[] ids)
        => new() { TotalCount = ids.Length, Items = ids.Select(id => new PartSearchItemDto { Id = id }).ToArray() };
}
