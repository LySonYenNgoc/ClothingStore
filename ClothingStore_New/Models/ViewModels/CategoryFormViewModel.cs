using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace ClothingStore.Models.ViewModels
{
    public class CategoryFormViewModel
    {
        public int CategoryID { get; set; }

        [Required(ErrorMessage = "Vui lÃ²ng nháº­p tÃªn danh má»¥c")]
        [StringLength(100, ErrorMessage = "TÃªn danh má»¥c khÃ´ng Ä‘Æ°á»£c vÆ°á»£t quÃ¡ 100 kÃ½ tá»±")]
        [Display(Name = "TÃªn danh má»¥c")]
        public string CategoryName { get; set; } = string.Empty;

        [Display(Name = "Danh má»¥c cha")]
        public int? ParentCategoryID { get; set; }

        [Display(Name = "Tráº¡ng thÃ¡i hoáº¡t Ä‘á»™ng")]
        public bool IsActive { get; set; } = true;

        [Display(Name = "Hien thi collection nay tren trang chu")]
        public bool IsHomeFeatured { get; set; }

        // DÃ¹ng Ä‘á»ƒ render dropdown list cho Category cha
        public List<SelectListItem> ParentCategories { get; set; } = new List<SelectListItem>();
    }
}

