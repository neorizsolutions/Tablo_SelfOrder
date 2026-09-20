using System.Collections.Generic;
using System.Linq;

namespace Tablo.Application.Common.Models
{
    public class PagedResponse<T>
    {
        public IEnumerable<T> Items { get; set; } = new List<T>();
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalCount { get; set; }
        public int TotalPages { get; set; }

        public PagedResponse()
        {
        }

        public PagedResponse(IEnumerable<T> items, int count, int pageNumber, int pageSize)
        {
            Page = pageNumber;
            PageSize = pageSize;
            TotalPages = (int)System.Math.Ceiling(count / (double)pageSize);
            TotalCount = count;
            Items = items;
        }
    }
}
