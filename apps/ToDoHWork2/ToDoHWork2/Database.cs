using System;
using System.IO;

namespace ToDoHWork2
{
    class Database
    {
        public WorkBook Data { get; } = new();
        private readonly string _pathFileData;

        public Database()
        {
            _pathFileData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                typeof(App).Assembly.GetName().Name);

            if (!Directory.Exists(_pathFileData))
                Directory.CreateDirectory(_pathFileData);

            _pathFileData = Path.Combine(_pathFileData, "Data.xml");

            var loadedData = WorkBook.Load<WorkBook>(_pathFileData);
            if (loadedData != null)
            {
                Data.Works = loadedData.Works;
            }
            else
            {
                Save();
            }
        }

        internal void SaveChecked()
        {
            var temporary = _pathFileData + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                var serializer = new System.Xml.Serialization.XmlSerializer(Data.GetType());
                using(var output = new FileStream(temporary, FileMode.CreateNew)) { serializer.Serialize(output, Data); output.Flush(true); }
                File.Move(temporary, _pathFileData, true);
            }
            finally { if(File.Exists(temporary)) File.Delete(temporary); }
        }

        internal void Save(string path = "")
        {
            if (string.IsNullOrEmpty(path))
            {
                path = _pathFileData;
            }
            WorkBook.Save(Data, path);
        }
    }
}
