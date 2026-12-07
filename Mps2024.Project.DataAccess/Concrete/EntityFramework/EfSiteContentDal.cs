using Mps2024.Core.DataAccess.EntityFramework;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.DataAccess.Concrete.EntityFramework
{
    public class EfSiteContentDal : EfEntityRepositoryBase<SiteContent, DemoContext>, ISiteContentDal
    {
        public EfSiteContentDal(DemoContext context) : base(context)
        {
        }
    }
}
