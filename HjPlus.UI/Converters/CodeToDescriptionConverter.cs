using System;
using System.Globalization;
using System.Windows.Data;
using Microsoft.Extensions.DependencyInjection; // Kell a GetRequiredService-hez
using HjPlus.Core.DomainServices;

namespace HjPlus.UI.Converters
{
    public class CodeToDescriptionConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (value is string code && !string.IsNullOrEmpty(code))
            {
                try
                {
                    // JAVÍTÁS: ((App)Application.Current)
                    // Így biztosan eléri a Services tulajdonságot
                    var myApp = (App)System.Windows.Application.Current;
                    var decoder = myApp.Services.GetService<CodeDecoderService>();

                    if (decoder != null)
                    {
                        var info = decoder.Decode(code);
                        if (info.IsSuccess)
                        {
                            return info.FullDescription;
                        }
                    }
                }
                catch
                {
                    // Design-time hiba elnyelése
                }
            }
            return "";
        }

        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotImplementedException();
        }
    }
}