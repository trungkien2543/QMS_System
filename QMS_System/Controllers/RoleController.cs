using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels.Role;
using QMS_System.ViewModels;
using QMS_System.Constants;
using Microsoft.AspNetCore.Authorization;

namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class RoleController(IRoleSvc roleSvc) : ControllerBase
    {
        private readonly IRoleSvc _roleSvc = roleSvc;


        // GET api/role/permissions  (danh sách quyền cố định để FE hiển thị checkbox)
        [HttpGet("Permissions")]
        public ActionResult<ApiResponse<IReadOnlyList<PermissionItem>>> GetPermissions()
            => Ok(ApiResponse<IReadOnlyList<PermissionItem>>.Ok(Permissions.All));


        // GET api/role
        [HttpGet]
        [Authorize(Policy = Permissions.RolePermission.View)]
        public async Task<ActionResult<ApiResponse<List<RoleListItem>>>> GetAll()
            => Ok(ApiResponse<List<RoleListItem>>.Ok(await _roleSvc.GetAllAsync()));

        // GET api/role/5  (chi tiết + toàn bộ account đang dùng)
        [HttpGet("{id:int}")]
        [Authorize(Policy = Permissions.RolePermission.View)]
        public async Task<ActionResult<ApiResponse<RoleDetail>>> GetById(int id)
            => Ok(ApiResponse<RoleDetail>.Ok(await _roleSvc.GetByIdAsync(id)));

        // POST api/role
        [HttpPost]
        [Authorize(Policy = Permissions.RolePermission.Create)]
        public async Task<ActionResult<ApiResponse<RoleDetail>>> Create([FromBody] RoleUpsert model)
        {
            var created = await _roleSvc.CreateAsync(model);
            return CreatedAtAction(nameof(GetById), new { id = created.Id },
                ApiResponse<RoleDetail>.Ok(created, "Tạo vai trò thành công", StatusCodes.Status201Created));
        }

        // PUT api/role/5
        [HttpPut("{id:int}")]
        [Authorize(Policy = Permissions.RolePermission.Update)]
        public async Task<ActionResult<ApiResponse<RoleDetail>>> Update(int id, [FromBody] RoleUpsert model)
        {
            var updated = await _roleSvc.UpdateAsync(id, model);
            return Ok(ApiResponse<RoleDetail>.Ok(updated, "Cập nhật vai trò thành công"));
        }

        // DELETE api/role/5
        [HttpDelete("{id:int}")]
        [Authorize(Policy = Permissions.RolePermission.Delete)]
        public async Task<ActionResult<ApiResponse<object>>> Delete(int id)
        {
            await _roleSvc.DeleteAsync(id);
            return Ok(ApiResponse<object>.Ok(null, "Xóa vai trò thành công"));
        }
    }
}
