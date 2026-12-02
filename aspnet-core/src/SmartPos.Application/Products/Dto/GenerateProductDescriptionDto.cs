namespace SmartPos.Products.Dto
{
    public class GenerateProductDescriptionInput
    {
        public string Name { get; set; }

        public string CategoryName { get; set; }

        public bool IsRestaurant { get; set; }

        public decimal? Price { get; set; }
    }

    public class GenerateProductDescriptionResultDto
    {
        public string Description { get; set; }
    }
}
