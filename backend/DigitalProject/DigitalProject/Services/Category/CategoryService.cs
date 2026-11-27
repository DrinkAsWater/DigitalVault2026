using DigitalProject.Exceptions;
using DigitalProject.Interface;
using DigitalProject.Interface.Category;
using DigitalProject.Request;
using DigitalProject.Response;

namespace DigitalProject.Services
{
    public class CategoryService : ICategoryService
    {
        private const string CacheKeyAll = "categories:all";

        private readonly ICategoryRepository _categoryRepository;
        private readonly ICacheService _cacheService;

        public CategoryService(ICategoryRepository categoryRepository, ICacheService cacheService)
        {
            _categoryRepository = categoryRepository;
            _cacheService = cacheService;
        }

        public async Task<IEnumerable<CategoryResponse>> GetAllAsync()
        {
            var cached = await _cacheService.GetAsync<IEnumerable<CategoryResponse>>(CacheKeyAll);
            if (cached != null)
                return cached;

            var result = await _categoryRepository.GetAllAsync();
            // 分類快取 10 分鐘（比商品久，因為較少變動）
            await _cacheService.SetAsync(CacheKeyAll, result, TimeSpan.FromMinutes(10));

            return result;
        }

        public async Task<IEnumerable<CategoryResponse>> GetAllAdminAsync() =>
            await _categoryRepository.GetAllAdminAsync();

        public async Task<CategoryResponse> GetByIdAsync(Guid id)
        {
            var category = await GetExistingAsync(id);
            return MapToResponse(category);
        }

        // 新增 / 修改 / 刪除分類時清除快取
        public async Task<CategoryResponse> CreateAsync(CreateCategoryRequest request)
        {
            var category = await _categoryRepository.CreateAsync(request);
            await _cacheService.RemoveAsync(CacheKeyAll);
            return MapToResponse(category);
        }

        public async Task UpdateAsync(Guid id, UpdateCategoryRequest request)
        {
            await GetExistingAsync(id);

            await _categoryRepository.UpdateAsync(id, request);
            await _cacheService.RemoveAsync(CacheKeyAll);
        }

        public async Task DeleteAsync(Guid id)
        {
            await GetExistingAsync(id);

            await _categoryRepository.DeleteAsync(id);
            await _cacheService.RemoveAsync(CacheKeyAll);
        }

        private async Task<Models.Category> GetExistingAsync(Guid id) =>
            await _categoryRepository.GetByIdAsync(id)
                ?? throw new AppException("分類不存在", 404);

        private static CategoryResponse MapToResponse(Models.Category category) => new()
        {
            Id = category.Id,
            Name = category.Name,
            Slug = category.Slug,
            Description = category.Description,
            SortOrder = category.SortOrder,
            IsVisible = category.IsVisible
        };
    }
}
