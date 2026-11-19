using AutoMapper;
using QMS_System.Models;
using QMS_System.ViewModels.Role;

namespace QMS_System.Mappers
{
    public class RoleProfile : Profile
    {
        public RoleProfile()
        {
            CreateMap<Account, RoleAccount>();

            CreateMap<Role, RoleListItem>()
                .ForMember(d => d.PermissionCount, o => o.MapFrom(s => s.ListPermission.Count))
                .ForMember(d => d.AccountCount, o => o.MapFrom(s => s.Accounts.Count));

            CreateMap<Role, RoleDetail>();

            CreateMap<RoleUpsert, Role>()
                .ForMember(d => d.Id, o => o.Ignore())
                .ForMember(d => d.Accounts, o => o.Ignore())
                .ForMember(d => d.Name, o => o.MapFrom(s => s.Name.Trim()))
                .ForMember(d => d.Description,
                    o => o.MapFrom(s => s.Description == null ? null : s.Description.Trim()))
                .ForMember(d => d.ListPermission,
                    o => o.MapFrom(s => s.ListPermission.Distinct().ToList()));
        }
    }
}
