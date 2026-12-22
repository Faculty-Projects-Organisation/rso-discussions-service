using System.Linq.Expressions;
using RSO.Core.BL;
using DiscussionEntity = RSO.Core.DiscussionModels.Discussion;
using RSO.Core.Repository;
using Xunit;

namespace RSO.Discussion.Tests.Logic;

public sealed class DiscussionLogicTests
{
    private sealed class Repo : IDiscussionRepository
    {
        public List<DiscussionEntity> Rows { get; } =
        [new() { DiscussionId = 1, AddId = 10, UserId = 20, DiscussionText = "One" },
         new() { DiscussionId = 2, AddId = 10, UserId = 21, DiscussionText = "Two" },
         new() { DiscussionId = 3, AddId = 11, UserId = 20, DiscussionText = "Three" }];
        public bool FailReads { get; set; }
        public Task<DiscussionEntity> GetByIdAsync(int id) =>
            Task.FromResult(Rows.SingleOrDefault(r => r.DiscussionId == id)!);
        public Task<IEnumerable<DiscussionEntity>> GetAllAsync() => FailReads
            ? Task.FromException<IEnumerable<DiscussionEntity>>(new InvalidOperationException("fake failure"))
            : Task.FromResult<IEnumerable<DiscussionEntity>>(Rows);
        public Task<DiscussionEntity> InsertAsync(DiscussionEntity entity)
        { Rows.Add(entity); return Task.FromResult(entity); }
        public Task InsertAsync(List<DiscussionEntity> entities)
        { Rows.AddRange(entities); return Task.CompletedTask; }
        public Task UpdateAsync(DiscussionEntity entity) => Task.CompletedTask;
        public Task DeleteDiscussionAsync(int id)
        { Rows.RemoveAll(x => x.DiscussionId == id); return Task.CompletedTask; }
        public Task<IEnumerable<DiscussionEntity>> GetManyAsync(Expression<Func<DiscussionEntity, bool>>? filter = null,
           Func<IQueryable<DiscussionEntity>, IOrderedQueryable<DiscussionEntity>>? orderBy = null,
           int? top = null, int? skip = null, params string[] includeProperties) => throw new NotSupportedException();
    }
    private sealed class Unit(Repo repo) : IUnitOfWork
    {
        public int Saves { get; private set; }
        public IDiscussionRepository DiscussionRepository => repo;
        public Task<int> SaveChangesAsync() { Saves++; return Task.FromResult(1); }
        public void Dispose() { }
    }
    [Fact] public async Task GetsAll() { using var unit = new Unit(new Repo()); Assert.Equal(3, (await new DiscussionLogic(unit).GetAllDiscussionsAsync()).Count); }
    [Fact] public async Task FiltersByAd() { using var unit = new Unit(new Repo()); Assert.Equal([1, 2], (await new DiscussionLogic(unit).GetDiscussionAsyncByAdIdAsync(10)).Select(d => d.DiscussionId)); }
    [Fact] public async Task FiltersByUser() { using var unit = new Unit(new Repo()); Assert.Equal([1, 3], (await new DiscussionLogic(unit).GetDiscussionsByUserIdAsync(20)).Select(d => d.DiscussionId)); }
    [Fact] public async Task MissingDiscussionReturnsNull() { using var unit = new Unit(new Repo()); Assert.Null(await new DiscussionLogic(unit).GetDiscussionAsync(999)); }
    [Fact] public async Task UpdatePreservesIdentityAndSaves()
    {
        var repo = new Repo(); using var unit = new Unit(repo);
        Assert.True(await new DiscussionLogic(unit).UpdateDiscussionAsync(new() { DiscussionId = 1, DiscussionText = "Edited" }));
        Assert.Equal("Edited", repo.Rows[0].DiscussionText); Assert.Equal(20, repo.Rows[0].UserId); Assert.Equal(1, unit.Saves);
    }
    [Fact] public async Task CreateSaves()
    {
        var repo = new Repo(); using var unit = new Unit(repo);
        var created = await new DiscussionLogic(unit).CreateDiscussionAsync(new() { DiscussionId = 4, DiscussionText = "New" });
        Assert.Equal(4, created.DiscussionId); Assert.Equal(1, unit.Saves);
    }
    [Fact] public async Task DeleteRemovesDiscussion()
    {
        var repo = new Repo(); using var unit = new Unit(repo);
        Assert.True(await new DiscussionLogic(unit).DeleteDiscussionAsync(new() { DiscussionId = 1 }));
        Assert.DoesNotContain(repo.Rows, x => x.DiscussionId == 1);
    }
    [Fact] public async Task ReadFailureReturnsEmptyList() { using var unit = new Unit(new Repo { FailReads = true }); Assert.Empty(await new DiscussionLogic(unit).GetAllDiscussionsAsync()); }
}
