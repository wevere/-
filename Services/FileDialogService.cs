using Microsoft.Win32;

namespace Nastiks.Services
{
    public sealed class FileDialogService
    {
        public string SelectImagePath()
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выбор изображения",
                Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp|Все файлы|*.*"
            };

            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        public string SavePdf(string defaultName)
        {
            var dialog = new SaveFileDialog
            {
                Title = "Экспорт в PDF",
                FileName = defaultName,
                Filter = "PDF|*.pdf"
            };

            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        public string SaveCsv(string defaultName)
        {
            var dialog = new SaveFileDialog
            {
                Title = "Экспорт в CSV",
                FileName = defaultName,
                Filter = "CSV|*.csv"
            };

            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }

        public string SaveBackup(string defaultName)
        {
            var dialog = new SaveFileDialog
            {
                Title = "Создание резервной копии",
                FileName = defaultName,
                DefaultExt = ".bak",
                AddExtension = true,
                Filter = "Резервная копия SQL Server|*.bak|Все файлы|*.*"
            };

            return dialog.ShowDialog() == true ? dialog.FileName : null;
        }
    }
}
