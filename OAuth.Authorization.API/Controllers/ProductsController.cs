using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace OAuth.Authorization.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ProductsController : ControllerBase
    {
        // Herkes erişebilir
        [HttpGet("public")]
        [AllowAnonymous]
        public IActionResult GetPublicProducts()
        {
            return Ok("Public products");
        }

        // Sadece giriş yapmış kullanıcılar
        [HttpGet("all")]
        [Authorize]
        public IActionResult GetAllProducts()
        {
            return Ok("All products");
        }

        // Role Based Authorization
        [HttpGet("admin")]
        [Authorize(Roles = "Admin")]
        public IActionResult GetAdminProducts()
        {
            return Ok("Welcome Admin!");
        }

        // Policy Based Authorization
        [HttpGet("reports")]
        [Authorize(Policy = "ReadProducts")]
        public IActionResult GetReports()
        {
            return Ok("You have read:products permission");
        }

        // Permission Based Authorization
        [HttpPost("create")]
        [Authorize(Policy = "CreateProducts")]
        public IActionResult CreateProduct()
        {
            return Ok("Product created successfully");
        }

        // Role + Permission birlikte
        [HttpDelete("{id}")]
        [Authorize(Policy = "AdminProductManagement")]
        public IActionResult DeleteProduct(int id)
        {
            return Ok($"Product {id} deleted successfully");
        }
    }
}
