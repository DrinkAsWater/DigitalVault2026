// Unit/CategoryServiceTests.cs
// Service 單元測試：Repository / Cache 用 NSubstitute 替身，不碰 DB、不碰 Redis
using DigitalProject.Exceptions;
using DigitalProject.Interface;
using DigitalProject.Interface.Category;
using DigitalProject.Request;
using DigitalProject.Services;
using FluentAssertions;
using NSubstitute;
using CategoryEntity = DigitalProject.Models.Category;

namespace DigitalProject.Tests.Unit
{
    public class CategoryServiceTests
    {
        private readonly ICategoryRepository _repo = Substitute.For<ICategoryRepository>();
        private readonly ICacheService _cache = Substitute.For<ICacheService>();

        private CategoryService CreateSut() => new(_repo, _cache);

        private void GivenCategoryExists(Guid id) =>
            _repo.GetByIdAsync(id).Returns(Task.FromResult<CategoryEntity?>(
                new CategoryEntity { Id = id, Name = "軟體", Slug = "software" }));

        [Fact]
        public async Task UpdateAsync_Existing_UpdatesOnce_AndClearsCache()
        {
            var id = Guid.NewGuid();
            GivenCategoryExists(id);
            var request = new UpdateCategoryRequest { Name = "軟體", Slug = "software" };

            await CreateSut().UpdateAsync(id, request);

            await _repo.Received(1).UpdateAsync(id, request);
            await _cache.Received(1).RemoveAsync("categories:all");
        }

        [Fact]
        public async Task UpdateAsync_NotFound_Throws404_AndDoesNotUpdate()
        {
            _repo.GetByIdAsync(Arg.Any<Guid>()).Returns(Task.FromResult<CategoryEntity?>(null));

            var act = () => CreateSut().UpdateAsync(Guid.NewGuid(), new UpdateCategoryRequest());

            (await act.Should().ThrowAsync<AppException>()).Which.StatusCode.Should().Be(404);
            await _repo.DidNotReceive().UpdateAsync(Arg.Any<Guid>(), Arg.Any<UpdateCategoryRequest>());
        }

        [Fact]
        public async Task DeleteAsync_Existing_DeletesAndClearsCache()
        {
            var id = Guid.NewGuid();
            GivenCategoryExists(id);

            await CreateSut().DeleteAsync(id);

            await _repo.Received(1).DeleteAsync(id);
            await _cache.Received(1).RemoveAsync("categories:all");
        }

        [Fact]
        public async Task GetByIdAsync_NotFound_Throws404()
        {
            _repo.GetByIdAsync(Arg.Any<Guid>()).Returns(Task.FromResult<CategoryEntity?>(null));

            var act = () => CreateSut().GetByIdAsync(Guid.NewGuid());

            (await act.Should().ThrowAsync<AppException>()).Which.StatusCode.Should().Be(404);
        }
    }
}
