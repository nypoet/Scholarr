using System;
using NLog;

namespace Scholarr.Core.Books
{
    public interface ICheckIfWorkShouldBeRefreshed
    {
        bool ShouldRefresh(Work work);
    }

    public class ShouldRefreshWork : ICheckIfWorkShouldBeRefreshed
    {
        private readonly Logger _logger;

        public ShouldRefreshWork(Logger logger)
        {
            _logger = logger;
        }

        public bool ShouldRefresh(Work work)
        {
            if (work.LastInfoSync < DateTime.UtcNow.AddDays(-60))
            {
                _logger.Trace("Book {0} last updated more than 60 days ago, should refresh.", work.Title);
                return true;
            }

            if (work.LastInfoSync >= DateTime.UtcNow.AddHours(-12))
            {
                _logger.Trace("Book {0} last updated less than 12 hours ago, should not be refreshed.", work.Title);
                return false;
            }

            if (work.ReleaseDate > DateTime.UtcNow.AddDays(-30))
            {
                _logger.Trace("Book {0} released less than 30 days ago, should refresh.", work.Title);
                return true;
            }

            _logger.Trace("Book {0} released long ago and recently refreshed, should not be refreshed.", work.Title);
            return false;
        }
    }
}
