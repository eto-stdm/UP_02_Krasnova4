using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace UP_02_Krasnova4.Models
{
    public partial class Product
    {
        public string FullPicturePath
        {
            get
            {
                if (string.IsNullOrWhiteSpace(picture))
                    return "/Images/picture.png";

                if (picture.StartsWith("Images/"))
                    return "/" + picture;

                return $"/Images/{picture}";
            }
        }

        public string CatAndName
        {
            get { return $"{Category.categoryid} | {name}"; }
        }

        public string RowBackground
        {
            get
            {
                if (amount <= 0) // Если товара нет на складе
                    return "LightBlue"; // Серый цвет (можно указать свой hex, например "#D3D3D3")

                if (discount > 17) // Если скидка больше 17%
                    return "#FFDEAD";

                return "Transparent"; // Обычный фон для остальных
            }
        }

        // 2. Итоговая цена со скидкой (для вывода рядом с перечеркнутой)
        public decimal FinalPrice
        {
            get
            {
                if (discount > 0)
                    return price * (100 - discount) / 100m;
                return price;
            }
        }

        // 3. Показывать ли старую перечеркнутую цену (только если есть скидка)
        public Visibility HasDiscountVisibility => discount > 0 ? Visibility.Visible : Visibility.Collapsed;

        // 4. Форматирование старой цены (если скидки нет — просто обычная цена)
        public TextDecorationCollection PriceDecoration => discount > 0 ? TextDecorations.Strikethrough : null;
        public string OldPriceColor => discount > 0 ? "Red" : "Black";
    }
}
