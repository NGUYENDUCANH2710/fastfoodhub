using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace FastFoodHubAPI.Controllers.Admin
{
    [Authorize(Roles = "Admin")]
    [ApiController]
    [Route("api/admin/products")]
    public class ProductImageController : ControllerBase
    {
        [HttpPost("upload-image")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> UploadImage(IFormFile file)
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { message = "No file uploaded or file is empty." });
            }

            // 1. Validate file size (limit to 5MB)
            const long maxFileSize = 5 * 1024 * 1024; // 5MB in bytes
            if (file.Length > maxFileSize)
            {
                return BadRequest(new { message = "File size exceeds the maximum limit of 5MB." });
            }

            // 2. Validate file extension (.jpg, .jpeg, .png)
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png" };
            var extension = Path.GetExtension(file.FileName).ToLower();
            if (!allowedExtensions.Contains(extension))
            {
                return BadRequest(new { message = "Invalid file extension. Only .jpg, .jpeg, and .png file formats are allowed." });
            }

            try
            {
                // 3. Define target physical folder path inside wwwroot
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "images", "products");
                
                // Ensure target directory exists
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // 4. Generate unique file name to avoid overwrite conflicts
                var uniqueFileName = Guid.NewGuid().ToString() + extension;
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                // 5. Save the file physically to disk
                using (var fileStream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(fileStream);
                }

                // 6. Return relative URL to be saved in DB
                var relativeUrl = $"/images/products/{uniqueFileName}";
                return Ok(new { imageUrl = relativeUrl });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while saving the image file.", error = ex.Message });
            }
        }
    }
}
