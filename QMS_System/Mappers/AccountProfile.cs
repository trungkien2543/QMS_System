using QMS_System.Models;
using QMS_System.ViewModels.Account;
using QMS_System.ViewModels.Counter;

namespace QMS_System.Mappers
{
    // Dùng AutoMapper.Profile đầy đủ vì ViewModels.Profile trùng tên với lớp Profile của AutoMapper
    public class AccountProfile : AutoMapper.Profile
    {
        public AccountProfile()
        {
            // ===== Entity -> ViewModel =====
            // RoleName tự lấy từ Role.Name; Counters (danh sách quầy được phân) map theo tên từ Account.Counters
            CreateMap<Counter, CounterRef>();
            CreateMap<Account, ProfileInfo>()
                .ForMember(d => d.AvatarUrl, o => o.Ignore());
            CreateMap<Account, AccountInfo>();

            // ===== ViewModel -> Entity =====
            // MemberList.Source: chỉ kiểm tra các thuộc tính phía ViewModel,
            // các thuộc tính khác của Account (PasswordHash, Avatar, UnitCode...) không bị đụng tới.
            CreateMap<AccountCreate, Account>(AutoMapper.MemberList.Source)
                .ForSourceMember(s => s.Password, o => o.DoNotValidate()) // mật khẩu được băm ở service
                .ForSourceMember(s => s.CounterCodes, o => o.DoNotValidate()) // service kiểm tra quầy rồi gán Counters
                .ForMember(d => d.UserName, o => o.MapFrom(s => s.UserName.Trim()))
                .ForMember(d => d.FullName, o => o.MapFrom(s => s.FullName.Trim()))
                .ForMember(d => d.Email, o => o.MapFrom(s => s.Email.Trim()))
                .ForMember(d => d.Phone, o => o.MapFrom(s => s.Phone == null ? null : s.Phone.Trim()))
                .ForMember(d => d.Counters, o => o.Ignore())
                .ForMember(d => d.CreatedAt, o => o.MapFrom(_ => DateTimeOffset.UtcNow));

            // Cập nhật từng phần: PreCondition bỏ qua trường nào người dùng không gửi (null)
            // Mục đích mapFrom là để sử dụng hàm trim chứ mapper tự biết gắn theo tên thuộc tính tương ứng
            CreateMap<AccountUpdate, Account>(AutoMapper.MemberList.Source)
                .ForSourceMember(s => s.CounterCodes, o => o.DoNotValidate())
                .ForMember(d => d.UserName, o =>
                {
                    o.PreCondition(s => !string.IsNullOrWhiteSpace(s.UserName));
                    o.MapFrom(s => s.UserName!.Trim());
                })
                .ForMember(d => d.FullName, o =>
                {
                    o.PreCondition(s => !string.IsNullOrWhiteSpace(s.FullName));
                    o.MapFrom(s => s.FullName!.Trim());
                })
                .ForMember(d => d.Email, o =>
                {
                    o.PreCondition(s => !string.IsNullOrWhiteSpace(s.Email));
                    o.MapFrom(s => s.Email!.Trim());
                })
                .ForMember(d => d.Phone, o =>
                {
                    o.PreCondition(s => s.Phone != null); // chuỗi rỗng = xóa số điện thoại
                    o.MapFrom(s => string.IsNullOrWhiteSpace(s.Phone) ? null : s.Phone.Trim());
                })
                .ForMember(d => d.RoleId, o => o.PreCondition(s => s.RoleId.HasValue))
                .ForMember(d => d.Status, o => o.PreCondition(s => s.Status.HasValue))
                // Đổi quầy cần kiểm tra quầy + phiên đang mở nên do AccountSvc xử lý, mapper không ghi
                .ForMember(d => d.Counters, o => o.Ignore());

            CreateMap<ProfileUpdate, Account>(AutoMapper.MemberList.Source)
                .ForMember(d => d.FullName, o =>
                {
                    o.PreCondition(s => !string.IsNullOrWhiteSpace(s.FullName));
                    o.MapFrom(s => s.FullName!.Trim());
                })
                .ForMember(d => d.Email, o =>
                {
                    o.PreCondition(s => !string.IsNullOrWhiteSpace(s.Email));
                    o.MapFrom(s => s.Email!.Trim());
                })
                .ForMember(d => d.Phone, o =>
                {
                    o.PreCondition(s => s.Phone != null); // chuỗi rỗng = xóa số điện thoại
                    o.MapFrom(s => string.IsNullOrWhiteSpace(s.Phone) ? null : s.Phone.Trim());
                })
                .ForSourceMember(s => s.Avatar, o => o.DoNotValidate()) // IFormFile -> byte[] do AccountSvc xử lý
                .ForMember(d => d.Avatar, o => o.Ignore());
        }
    }
}