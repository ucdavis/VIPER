using System.Linq.Expressions;
using Viper.Models.RAPS;

namespace Viper.Areas.RAPS.Services
{
    public class RAPSSecurityServiceWrapper : IRAPSSecurityServiceWrapper
    {
        private readonly RAPSSecurityService _RAPSSecurityService;

        public RAPSSecurityServiceWrapper(RAPSSecurityService myDependency)
        {
            _RAPSSecurityService = myDependency;
        }

        static public Expression<Func<TblRole, bool>> FilterRolesToInstance(string instance)
        {
            return RAPSSecurityService.FilterRolesToInstance(instance);
        }

        public bool RoleBelongsToInstance(string instance, TblRole role)
        {
            return RAPSSecurityService.RoleBelongsToInstance(instance, role);
        }

        public bool IsAllowedTo(string action, string? Instance)
        {
            return _RAPSSecurityService.IsAllowedTo(action, Instance);
        }

        public virtual List<int> GetControlledRoleIds(string? userId)
        {
            return _RAPSSecurityService.GetControlledRoleIds(userId);
        }
    }

    public interface IRAPSSecurityServiceWrapper
    {
        public bool RoleBelongsToInstance(string instance, TblRole role);
        bool IsAllowedTo(string action, string? Instance);

        List<int> GetControlledRoleIds(string? userId);
    }
}
