namespace DigitalProject.Response
{
    public class PagedResponse<T>
    {
        public List<T> Data { get; set; } = new();
        public int Total { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)Total / PageSize);
        public bool HasPrev => Page > 1;
        public bool HasNext => Page < TotalPages;

        // Entity 分頁 → DTO 分頁，取代各 Service 手寫的 new PagedResponse<...> { ... }
        public PagedResponse<TOut> Map<TOut>(Func<T, TOut> selector) => new()
        {
            Data = Data.Select(selector).ToList(),
            Total = Total,
            Page = Page,
            PageSize = PageSize
        };
    }
}
