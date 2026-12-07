using Mps2024.Core.DataAccess.EntityFramework;
using Mps2024.Project.DataAccess.Abstract;
using Mps2024.Project.Entities.Entities.Concrete;

namespace Mps2024.Project.DataAccess.Concrete.EntityFramework
{
    public class EfPackageDefinitionDal : EfEntityRepositoryBase<PackageDefinition, DemoContext>, IPackageDefinitionDal
    {
        public EfPackageDefinitionDal(DemoContext context) : base(context)
        {
        }
    }
}
