// Test quy định file chứng từ.
using Fin.Service.Finance.Services;

namespace Fin.Tests.Unit.Services
{
    /// <summary>Kiểm tra loại file, dung lượng và việc xem trực tiếp chứng từ.</summary>
    public sealed class AttachmentRulesTests
    {
        /// <summary>Nhận PDF / ảnh; từ chối đuôi không hỗ trợ, file rỗng, file quá 10 MB với đúng câu báo lỗi.</summary>
        [Theory]
        [InlineData("hoa-don.pdf", 1024, null)]
        [InlineData("anh.JPG", 1024, null)]
        [InlineData("virus.exe", 1024, "không được hỗ trợ")]
        [InlineData("rong.pdf", 0, "rỗng")]
        [InlineData("to.pdf", 11 * 1024 * 1024, "vượt quá 10 MB")]
        public void Validates_type_and_size(string fileName, long length, string? expectedError)
        {
            var error = AttachmentRules.Validate(fileName, length);

            if (expectedError is null)
            {
                Assert.Null(error);
            }
            else
            {
                Assert.Contains(expectedError, error);
            }
        }

        /// <summary>Chỉ ảnh, PDF và file chữ được mở thẳng trên trình duyệt.</summary>
        [Fact]
        public void Only_images_pdf_and_text_open_in_the_browser()
        {
            Assert.True(AttachmentRules.CanPreview("image/png"));
            Assert.True(AttachmentRules.CanPreview("application/pdf"));
            Assert.False(AttachmentRules.CanPreview("application/zip"));
        }
    }
}
