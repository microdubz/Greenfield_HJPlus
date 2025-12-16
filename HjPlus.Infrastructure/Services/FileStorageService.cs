using System;
using System.IO;
using System.Threading.Tasks;

namespace HjPlus.Infrastructure.Services
{
    public class FileStorageService
    {
        // Az alkalmazás mappájában lévő "ProjectData" mappába mentünk
        private readonly string _rootPath;

        public FileStorageService()
        {
            _rootPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "ProjectData");
            if (!Directory.Exists(_rootPath)) Directory.CreateDirectory(_rootPath);
        }

        public async Task<string> SaveFileAsync(string sourceFilePath, int projectId, string category)
        {
            // Cél mappa: ProjectData / {ProjectId} / {Category}
            // Pl: ProjectData/15/Számlák/
            string projectPath = Path.Combine(_rootPath, projectId.ToString());
            string categoryPath = Path.Combine(projectPath, category);

            if (!Directory.Exists(categoryPath)) Directory.CreateDirectory(categoryPath);

            // Fájlnév generálás (hogy ne írjuk felül a régit, ha ugyanaz a neve)
            string fileName = Path.GetFileName(sourceFilePath);
            string uniqueFileName = $"{DateTime.Now:yyyyMMdd_HHmmss}_{fileName}";
            string destinationPath = Path.Combine(categoryPath, uniqueFileName);

            // Másolás (Async módon, bár a File.Copy nem az, de Task.Run-ba csomagoljuk)
            await Task.Run(() => File.Copy(sourceFilePath, destinationPath));

            // Visszaadjuk a relatív útvonalat, amit mentünk a DB-be
            // Relatív: 15\Számlák\20251212_szamla.pdf
            return Path.Combine(projectId.ToString(), category, uniqueFileName);
        }

        public void OpenFile(string relativePath)
        {
            string fullPath = Path.Combine(_rootPath, relativePath);
            if (File.Exists(fullPath))
            {
                // Megnyitás az alapértelmezett társított programmal (pl. PDF olvasó)
                new System.Diagnostics.Process
                {
                    StartInfo = new System.Diagnostics.ProcessStartInfo(fullPath)
                    {
                        UseShellExecute = true
                    }
                }.Start();
            }
            else
            {
                throw new FileNotFoundException("A fájl nem található!", fullPath);
            }
        }
    }
}