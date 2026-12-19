using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using QMS_System.Constants;
using QMS_System.Helpers.Extensions;
using QMS_System.Services.Interfaces;
using QMS_System.ViewModels;
using QMS_System.ViewModels.News;

namespace QMS_System.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class NewsController : ControllerBase
    {
        private readonly INewsSvc _newsSvc;

        public NewsController(INewsSvc newsSvc)
        {
            _newsSvc = newsSvc;
        }

        [HttpGet]
        [Authorize(Policy = Permissions.NewsPermission.View)]
        public async Task<IActionResult> GetList(
            [FromQuery] PagingRequest paging, [FromQuery] NewsFilter filter)
        {
            var result = await _newsSvc.GetListAsync(User.GetUnitCode(), paging, filter);
            return Ok(ApiResponse<PagedResponse<NewsListItemResponse>>.Ok(result));
        }

        [HttpGet("{id:int}")]
        [Authorize(Policy = Permissions.NewsPermission.View)]
        public async Task<IActionResult> GetById(int id)
        {
            var result = await _newsSvc.GetByIdAsync(User.GetUnitCode(), id);
            return Ok(ApiResponse<NewsDetailResponse>.Ok(result));
        }

        [HttpPost]
        [Authorize(Policy = Permissions.NewsPermission.Create)]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Create([FromForm] NewsCreateRequest request)
        {
            var result = await _newsSvc.CreateAsync(User.GetUnitCode(), User.GetAccountId(), request);
            return StatusCode(StatusCodes.Status201Created,
                ApiResponse<NewsDetailResponse>.Ok(result, "Thêm tin tức thành công", StatusCodes.Status201Created));
        }

        [HttpPut("{id:int}")]
        [Authorize(Policy = Permissions.NewsPermission.Update)]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> Update(int id, [FromForm] NewsUpdateRequest request)
        {
            var result = await _newsSvc.UpdateAsync(User.GetUnitCode(), User.GetAccountId(), id, request);
            return Ok(ApiResponse<NewsDetailResponse>.Ok(result, "Cập nhật tin tức thành công"));
        }

        [HttpDelete("{id:int}")]
        [Authorize(Policy = Permissions.NewsPermission.Delete)]
        public async Task<IActionResult> Delete(int id)
        {
            await _newsSvc.DeleteAsync(User.GetUnitCode(), id);
            return Ok(ApiResponse<object>.Ok(null, "Xóa tin tức thành công"));
        }

        [HttpPost("delete-many")]
        [Authorize(Policy = Permissions.NewsPermission.Delete)]
        public async Task<IActionResult> DeleteMany([FromBody] NewsDeleteManyRequest request)
        {
            var result = await _newsSvc.DeleteManyAsync(User.GetUnitCode(), request);
            return Ok(ApiResponse<NewsDeleteManyResponse>.Ok(result, $"Đã xóa {result.DeletedCount} tin tức"));
        }

        [HttpGet("app")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAppList(
            [FromQuery] string unitCode, [FromQuery] PagingRequest paging)
        {
            var result = await _newsSvc.GetAppListAsync(unitCode, paging);
            return Ok(ApiResponse<PagedResponse<NewsAppResponse>>.Ok(result));
        }

        [HttpGet("app/{id:int}")]
        [AllowAnonymous]
        public async Task<IActionResult> GetAppById(int id, [FromQuery] string unitCode)
        {
            var result = await _newsSvc.GetAppByIdAsync(unitCode, id);
            return Ok(ApiResponse<NewsAppDetailResponse>.Ok(result));
        }
    }
}