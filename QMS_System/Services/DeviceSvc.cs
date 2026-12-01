using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.EntityFrameworkCore;
using QMS_System.Exceptions;
using QMS_System.Helpers;
using QMS_System.Models;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels;
using QMS_System.ViewModels.Device;
using System.Linq;
using System.Net;

namespace QMS_System.Services
{
    public class DeviceSvc : IDeviceSvc
    {
        // Quá ngần này giây không có heartbeat thì coi là Offline
        private const int OfflineAfterSeconds = 60;

        private readonly MyDBContext _context;
        private readonly IMapper _mapper;

        public DeviceSvc(MyDBContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
        }

        public async Task<PagedResponse<DeviceResponse>> GetListAsync(string unitCode, DeviceFilterRequest request)
        {
            var cutoff = GetCutoff();

            var query = _context.Devices
                .AsNoTracking()
                .Where(x => x.UnitCode == unitCode);

            if (!string.IsNullOrWhiteSpace(request.Keyword))
            {
                var keyword = request.Keyword.Trim().ToLower();

                query = query.Where(x =>
                    x.Code.ToLower().Contains(keyword)
                    || x.Name.ToLower().Contains(keyword)
                    || (x.IpAddress != null && x.IpAddress.ToLower().Contains(keyword))
                    || x.Services.Any(s => s.Code.ToLower().Contains(keyword) || s.Name.ToLower().Contains(keyword))
                    || x.Counters.Any(c => c.Code.ToLower().Contains(keyword) || c.Name.ToLower().Contains(keyword)));
            }

            if (request.Status.HasValue)
                query = query.Where(x => x.Status == request.Status.Value);

            if (request.ConnectionStatus.HasValue)
            {
                query = request.ConnectionStatus == DeviceConnectionStatus.Online
                    ? query.Where(x => x.LastHeartbeatAt != null && x.LastHeartbeatAt >= cutoff)
                    : query.Where(x => x.LastHeartbeatAt == null || x.LastHeartbeatAt < cutoff);
            }

            var totalItems = await query.CountAsync();

            var items = await query
                .OrderBy(x => x.Name)
                .ThenBy(x => x.Code)
                .Skip(request.Skip)
                .Take(request.PageSize)
                .ProjectTo<DeviceResponse>(_mapper.ConfigurationProvider)
                .ToListAsync();

            items.ForEach(x => SetConnectionStatus(x, cutoff));

            return new PagedResponse<DeviceResponse>
            {
                Items = items,
                Page = request.Page,
                PageSize = request.PageSize,
                TotalItems = totalItems
            };
        }

        public async Task<DeviceResponse> GetByCodeAsync(string unitCode, string code)
        {
            var device = await _context.Devices
                .AsNoTracking()
                .Where(x => x.Code == code && x.UnitCode == unitCode)
                .ProjectTo<DeviceResponse>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync()
                ?? throw new NotFoundException("Không tìm thấy thiết bị");

            SetConnectionStatus(device, GetCutoff());
            return device;
        }

        public async Task<DeviceResponse> CreateAsync(string unitCode, CreateDeviceRequest request)
        {
            var code = request.Code.Trim();

            if (await _context.Devices.AnyAsync(x => x.Code == code))
                throw new ConflictException("Mã thiết bị đã tồn tại");

            var ip = NormalizeIp(request.IpAddress);
            var showQueue = ResolveShowQueue(request.Type, request.ShowQueue);

            ValidateAssignmentByType(request.Type, request.ServiceCodes, request.CounterCodes);

            var (services, counters) = await ResolveRelationsAsync(
                unitCode, request.ServiceCodes, request.CounterCodes);

            var device = new Device
            {
                Code = code,
                UnitCode = unitCode,
                Name = request.Name.Trim(),
                Type = request.Type,
                Status = request.Status,
                IpAddress = ip,
                Volume = request.Volume,
                ShowQueue = showQueue,
                CreatedAt = DateTimeOffset.UtcNow,
                Services = services,
                Counters = counters
            };

            _context.Devices.Add(device);
            await _context.SaveChangesSafeAsync();

            var response = _mapper.Map<DeviceResponse>(device);
            SetConnectionStatus(response, GetCutoff());
            return response;
        }

        // ---------- private ----------

        private static DateTimeOffset GetCutoff() =>
            DateTimeOffset.UtcNow.AddSeconds(-OfflineAfterSeconds);

        private static void SetConnectionStatus(DeviceResponse item, DateTimeOffset cutoff)
        {
            item.ConnectionStatus = item.LastHeartbeatAt != null && item.LastHeartbeatAt >= cutoff
                ? DeviceConnectionStatus.Online
                : DeviceConnectionStatus.Offline;
        }

        private static List<string> Distinct(List<string> codes) =>
            codes.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).Distinct().ToList();

        private static string? NormalizeIp(string? ip)
        {
            if (string.IsNullOrWhiteSpace(ip)) return null;

            if (!IPAddress.TryParse(ip.Trim(), out var parsed))
                throw new BadRequestException("Địa chỉ IP không hợp lệ");

            return parsed.ToString();
        }

        private static bool? ResolveShowQueue(DeviceType type, bool? showQueue)
        {
            var isScreen = type == DeviceType.CenterScreen || type == DeviceType.CounterScreen;

            if (isScreen) return showQueue ?? true;

            if (showQueue.HasValue)
                throw new BadRequestException("Chỉ màn hình trung tâm và màn hình quầy mới có tùy chọn hiển thị hàng đợi");

            return null;
        }

        private static void ValidateAssignmentByType(
            DeviceType type, List<string> serviceCodes, List<string> counterCodes)
        {
            var serviceCount = Distinct(serviceCodes).Count;
            var counterCount = Distinct(counterCodes).Count;

            switch (type)
            {
                case DeviceType.CenterScreen:
                    if (serviceCount > 0)
                        throw new BadRequestException("Màn hình trung tâm không được gán dịch vụ");
                    if (counterCount < 1)
                        throw new BadRequestException("Màn hình trung tâm phải gán ít nhất 1 quầy");
                    break;

                case DeviceType.CounterScreen:
                    if (serviceCount > 0)
                        throw new BadRequestException("Màn hình quầy không được gán dịch vụ");
                    if (counterCount != 1)
                        throw new BadRequestException("Màn hình quầy chỉ được gán đúng 1 quầy");
                    break;

                case DeviceType.Kiosk:
                case DeviceType.FeedbackDevice:
                    if (counterCount > 0)
                        throw new BadRequestException("Loại thiết bị này không được gán quầy");
                    if (serviceCount < 1)
                        throw new BadRequestException("Loại thiết bị này phải gán ít nhất 1 dịch vụ");
                    break;

                default:
                    throw new BadRequestException("Loại thiết bị không hợp lệ");
            }
        }

        private async Task<(List<Service> Services, List<Counter> Counters)> ResolveRelationsAsync(
            string unitCode, List<string> serviceCodes, List<string> counterCodes)
        {
            var sCodes = Distinct(serviceCodes);
            var cCodes = Distinct(counterCodes);

            var services = await _context.Services.Where(x => sCodes.Contains(x.Code)).ToListAsync();
            var counters = await _context.Counters.Where(x => cCodes.Contains(x.Code)).ToListAsync();

            var missingServices = sCodes.Except(services.Select(x => x.Code)).ToList();
            if (missingServices.Count > 0)
                throw new NotFoundException($"Không tìm thấy dịch vụ: {string.Join(", ", missingServices)}");

            var missingCounters = cCodes.Except(counters.Select(x => x.Code)).ToList();
            if (missingCounters.Count > 0)
                throw new NotFoundException($"Không tìm thấy quầy: {string.Join(", ", missingCounters)}");

            if (services.Any(x => x.UnitCode != unitCode) || counters.Any(x => x.UnitCode != unitCode))
                throw new BadRequestException("Dịch vụ/quầy phải thuộc cùng đơn vị với thiết bị");

            return (services, counters);
        }
    }
}