namespace SurveyAdmin.Models
{
    public class PagingInfo
    {
        public int CurrentPage { get; set; } = 1;
        public int TotalCount { get; set; }
        public int PageSize { get; set; } = 20;
        public int TotalPages =>
            (int)Math.Ceiling((double)TotalCount / PageSize);
        public int StartRow => (CurrentPage - 1) * PageSize + 1;
        public int EndRow => CurrentPage * PageSize;
        public bool HasPrev => CurrentPage > 1;
        public bool HasNext => CurrentPage < TotalPages;
    }
}