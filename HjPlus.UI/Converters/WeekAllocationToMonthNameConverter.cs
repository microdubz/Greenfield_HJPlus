using System;
using System.Globalization;
using System.Windows.Data;

namespace HjPlus.UI.Converters
{
    public class WeekAllocationToMonthNameConverter : IMultiValueConverter
    {
        public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
        {
            // values[0]: Hónap száma (int)
            // values[1]: Súly/Arány (double) - ez lehet 0.42 vagy 42.0, kezeljük mindkettőt

            if (values.Length >= 2 && values[0] is int month && month >= 1 && month <= 12)
            {
                // Magyar hónapnév kinyerése
                // Használhatunk fixen magyart, vagy a rendszer beállítást
                var huCulture = new CultureInfo("hu-HU");
                string monthName = huCulture.DateTimeFormat.GetMonthName(month);

                // Nagy kezdőbetűsítés (mert a standard formátum kisbetűs lehet magyarul)
                if (!string.IsNullOrEmpty(monthName))
                    monthName = char.ToUpper(monthName[0]) + monthName.Substring(1);

                double weight = 0;
                if (values[1] is double d) weight = d;
                else if (values[1] is float f) weight = f;

                // Ha 0 és 1 közötti a szám (pl. 0.4285), akkor szorozzuk 100-zal
                // Ha már százalék (pl. 42.85), akkor hagyjuk. 
                // (Mivel a javításnál Weight-re álltunk át, ami 0-1, ezért szorozni kell).
                double percentage = (weight <= 1.0 && weight > 0) ? weight * 100 : weight;

                return $"{monthName} ({percentage:N0}%)";
            }

            return string.Empty;
        }

        public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}