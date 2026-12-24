using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ArtGallery.Persistence.Migrations
{
    /// <summary>
    /// Wikimedia no longer serves the thumbnail widths these seeded links used (256, 600, 687 and 800 px).
    /// Written by hand instead of the scaffolded UpdateData: a row is changed only while it still holds the
    /// old link, so an image that was replaced in the application stays.
    /// </summary>
    public partial class FixBrokenSeedImageUrls : Migration
    {
        private static readonly (string Table, string Column, string Id, string OldUrl, string NewUrl)[] Links =
        [
            ("ArtistImages", "PictureUrl", "0c6aeae0-5c40-4085-8993-7d7b5db21220",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/b/ba/Leonardo_self.jpg/256px-Leonardo_self.jpg",
                "https://upload.wikimedia.org/wikipedia/commons/b/ba/Leonardo_self.jpg"),
            ("ArtistImages", "PictureUrl", "0c6aeae0-5c40-4085-8993-7d7b5db21221",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/5/5e/Miguel_%C3%81ngel%2C_por_Daniele_da_Volterra_%28detalle%29.jpg/256px-Miguel_%C3%81ngel%2C_por_Daniele_da_Volterra_%28detalle%29.jpg",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/5/5e/Miguel_%C3%81ngel%2C_por_Daniele_da_Volterra_%28detalle%29.jpg/500px-Miguel_%C3%81ngel%2C_por_Daniele_da_Volterra_%28detalle%29.jpg"),
            ("ArtistImages", "PictureUrl", "0c6aeae0-5c40-4085-8993-7d7b5db21222",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/d/d4/Sandro_Botticelli_083.jpg/256px-Sandro_Botticelli_083.jpg",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/d/d4/Sandro_Botticelli_083.jpg/500px-Sandro_Botticelli_083.jpg"),
            ("ArtistImages", "PictureUrl", "0c6aeae0-5c40-4085-8993-7d7b5db21223",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/7/73/Bild-Ottavio_Leoni%2C_Caravaggio.jpg/256px-Bild-Ottavio_Leoni%2C_Caravaggio.jpg",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/7/73/Bild-Ottavio_Leoni%2C_Caravaggio.jpg/500px-Bild-Ottavio_Leoni%2C_Caravaggio.jpg"),
            ("Paintings", "ImageUrl", "1c6aeae0-5c40-4085-8993-7d7b5db21224",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/e/ec/Mona_Lisa%2C_by_Leonardo_da_Vinci%2C_from_C2RMF_retouched.jpg/687px-Mona_Lisa%2C_by_Leonardo_da_Vinci%2C_from_C2RMF_retouched.jpg",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/e/ec/Mona_Lisa%2C_by_Leonardo_da_Vinci%2C_from_C2RMF_retouched.jpg/1280px-Mona_Lisa%2C_by_Leonardo_da_Vinci%2C_from_C2RMF_retouched.jpg"),
            ("Paintings", "ImageUrl", "1c6aeae0-5c40-4085-8993-7d7b5db21225",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/4/4b/%C3%9Altima_Cena_-_Da_Vinci_5.jpg/800px-%C3%9Altima_Cena_-_Da_Vinci_5.jpg",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/4/4b/%C3%9Altima_Cena_-_Da_Vinci_5.jpg/1280px-%C3%9Altima_Cena_-_Da_Vinci_5.jpg"),
            ("Paintings", "ImageUrl", "1c6aeae0-5c40-4085-8993-7d7b5db21227",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/1/18/Last_Judgement_%28Michelangelo%29.jpg/600px-Last_Judgement_%28Michelangelo%29.jpg",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/1/18/Last_Judgement_%28Michelangelo%29.jpg/1280px-Last_Judgement_%28Michelangelo%29.jpg"),
            ("Paintings", "ImageUrl", "1c6aeae0-5c40-4085-8993-7d7b5db21228",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/0/0b/Sandro_Botticelli_-_La_nascita_di_Venere_-_Google_Art_Project_-_edited.jpg/800px-Sandro_Botticelli_-_La_nascita_di_Venere_-_Google_Art_Project_-_edited.jpg",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/0/0b/Sandro_Botticelli_-_La_nascita_di_Venere_-_Google_Art_Project_-_edited.jpg/1280px-Sandro_Botticelli_-_La_nascita_di_Venere_-_Google_Art_Project_-_edited.jpg"),
            ("Paintings", "ImageUrl", "1c6aeae0-5c40-4085-8993-7d7b5db21229",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/3/3c/Botticelli-primavera.jpg/800px-Botticelli-primavera.jpg",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/3/3c/Botticelli-primavera.jpg/1280px-Botticelli-primavera.jpg"),
            ("Paintings", "ImageUrl", "1c6aeae0-5c40-4085-8993-7d7b5db21230",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/4/48/The_Calling_of_Saint_Matthew-Caravaggo_%281599-1600%29.jpg/800px-The_Calling_of_Saint_Matthew-Caravaggo_%281599-1600%29.jpg",
                "https://upload.wikimedia.org/wikipedia/commons/thumb/4/48/The_Calling_of_Saint_Matthew-Caravaggo_%281599-1600%29.jpg/1280px-The_Calling_of_Saint_Matthew-Caravaggo_%281599-1600%29.jpg")
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var link in Links)
            {
                ReplaceUrl(migrationBuilder, link.Table, link.Column, link.Id, link.OldUrl, link.NewUrl);
            }
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var link in Links)
            {
                ReplaceUrl(migrationBuilder, link.Table, link.Column, link.Id, link.NewUrl, link.OldUrl);
            }
        }

        // The values are the constants above: percent-encoded URLs without quotes.
        private static void ReplaceUrl(MigrationBuilder migrationBuilder, string table, string column, string id,
            string from, string to)
        {
            migrationBuilder.Sql(
                $"UPDATE [{table}] SET [{column}] = N'{to}' WHERE [Id] = '{id}' AND [{column}] = N'{from}';");
        }
    }
}
