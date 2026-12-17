using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Frenil.PlatformServices.CloudSave
{
    /// <summary>
    /// 기기 안의 저장 사본. 사용자마다 따로 둔다(한 기기에서 계정을 바꿔도 섞이지 않는다).
    /// 저장할 때 이전 파일을 백업으로 남기고, 클라우드에 아직 못 올린 슬롯을 표시한다.
    /// </summary>
    public interface ISlotStore
    {
        string ReadMain(string playerKey, string slot);

        /// <summary>바로 전 저장. 본 파일이 깨졌을 때 읽는다.</summary>
        string ReadBackup(string playerKey, string slot);

        void Write(string playerKey, string slot, string text);

        /// <summary>본 파일만 바꾼다. 백업은 그대로 둔다. 본 파일이 깨졌을 때 쓴다(깨진 파일을 백업 자리로 돌리면 성한 백업을 잃는다).</summary>
        void Repair(string playerKey, string slot, string text);

        void Delete(string playerKey, string slot);

        bool IsDirty(string playerKey, string slot);

        void SetDirty(string playerKey, string slot, bool dirty);

        IReadOnlyList<string> DirtySlots(string playerKey);
    }

    /// <summary>
    /// persistentDataPath 아래 파일 저장소. 쓰기는 임시 파일에 쓴 뒤 바꿔 끼워, 쓰는 중에 앱이 꺼져도 본 파일이 반만 남지 않는다.
    /// WebGL은 persistentDataPath가 IndexedDB에 붙어 있고 Unity 6이 쓰기 뒤 동기화를 한다(SPEC 6.5).
    /// </summary>
    public sealed class FileSlotStore : ISlotStore
    {
        private const string MainExt = ".sav";
        private const string BackupExt = ".bak";
        private const string TempExt = ".tmp";
        private const string DirtyExt = ".dirty";

        public FileSlotStore(string root = null)
        {
            Root = root ?? Path.Combine(Application.persistentDataPath, "PlatformServices", "cloudsave");
        }

        public string Root { get; }

        public string PathOf(string playerKey, string slot) => Path.Combine(Root, Safe(playerKey), Safe(slot) + MainExt);

        public string ReadMain(string playerKey, string slot) => ReadOrNull(PathOf(playerKey, slot));

        public string ReadBackup(string playerKey, string slot) => ReadOrNull(Path.ChangeExtension(PathOf(playerKey, slot), BackupExt));

        public void Write(string playerKey, string slot, string text) => Swap(PathOf(playerKey, slot), text, keepBackup: true);

        public void Repair(string playerKey, string slot, string text) => Swap(PathOf(playerKey, slot), text, keepBackup: false);

        private static void Swap(string main, string text, bool keepBackup)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(main));
            var temp = Path.ChangeExtension(main, TempExt);
            File.WriteAllText(temp, text, new UTF8Encoding(false));

            if (File.Exists(main))
            {
                File.Replace(temp, main, keepBackup ? Path.ChangeExtension(main, BackupExt) : null, true);
            }
            else
            {
                File.Move(temp, main);
            }
        }

        public void Delete(string playerKey, string slot)
        {
            var main = PathOf(playerKey, slot);
            foreach (var ext in new[] { MainExt, BackupExt, TempExt, DirtyExt })
            {
                var path = Path.ChangeExtension(main, ext);
                if (File.Exists(path)) File.Delete(path);
            }
        }

        public bool IsDirty(string playerKey, string slot) => File.Exists(Path.ChangeExtension(PathOf(playerKey, slot), DirtyExt));

        public void SetDirty(string playerKey, string slot, bool dirty)
        {
            var path = Path.ChangeExtension(PathOf(playerKey, slot), DirtyExt);
            if (dirty)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.WriteAllText(path, slot);
            }
            else if (File.Exists(path))
            {
                File.Delete(path);
            }
        }

        public IReadOnlyList<string> DirtySlots(string playerKey)
        {
            var folder = Path.Combine(Root, Safe(playerKey));
            var list = new List<string>();
            if (!Directory.Exists(folder)) return list;
            foreach (var file in Directory.GetFiles(folder, "*" + DirtyExt))
            {
                // 슬롯 이름은 표시 파일 안에 원래대로 적혀 있다(파일 이름은 안전한 문자로 바꾼 것).
                var slot = File.ReadAllText(file).Trim();
                if (slot.Length > 0) list.Add(slot);
            }

            list.Sort(StringComparer.Ordinal);
            return list;
        }

        private static string ReadOrNull(string path) => File.Exists(path) ? File.ReadAllText(path) : null;

        private static string Safe(string name)
        {
            if (string.IsNullOrEmpty(name)) return "_";
            var builder = new StringBuilder(name.Length);
            foreach (var c in name)
            {
                builder.Append(char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_');
            }

            return builder.ToString();
        }
    }

    /// <summary>메모리 저장소. 테스트가 쓴다. 같은 인스턴스를 넘기면 서비스를 다시 만들어도(앱 재시작) 남는다.</summary>
    public sealed class MemorySlotStore : ISlotStore
    {
        private readonly Dictionary<string, string> _main = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, string> _backup = new Dictionary<string, string>(StringComparer.Ordinal);
        private readonly Dictionary<string, HashSet<string>> _dirty = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        public string ReadMain(string playerKey, string slot) => _main.TryGetValue(Key(playerKey, slot), out var text) ? text : null;

        public string ReadBackup(string playerKey, string slot) => _backup.TryGetValue(Key(playerKey, slot), out var text) ? text : null;

        public void Write(string playerKey, string slot, string text)
        {
            var key = Key(playerKey, slot);
            if (_main.TryGetValue(key, out var old)) _backup[key] = old;
            _main[key] = text;
        }

        public void Repair(string playerKey, string slot, string text) => _main[Key(playerKey, slot)] = text;

        /// <summary>본 파일만 바꾼다(깨짐 흉내).</summary>
        public void Corrupt(string playerKey, string slot, string text) => _main[Key(playerKey, slot)] = text;

        public void Delete(string playerKey, string slot)
        {
            var key = Key(playerKey, slot);
            _main.Remove(key);
            _backup.Remove(key);
            SetDirty(playerKey, slot, false);
        }

        public bool IsDirty(string playerKey, string slot) => _dirty.TryGetValue(playerKey ?? string.Empty, out var set) && set.Contains(slot);

        public void SetDirty(string playerKey, string slot, bool dirty)
        {
            var key = playerKey ?? string.Empty;
            if (!_dirty.TryGetValue(key, out var set)) _dirty[key] = set = new HashSet<string>(StringComparer.Ordinal);
            if (dirty) set.Add(slot);
            else set.Remove(slot);
        }

        public IReadOnlyList<string> DirtySlots(string playerKey)
        {
            var list = _dirty.TryGetValue(playerKey ?? string.Empty, out var set) ? new List<string>(set) : new List<string>();
            list.Sort(StringComparer.Ordinal);
            return list;
        }

        private static string Key(string playerKey, string slot) => (playerKey ?? string.Empty) + "/" + slot;
    }
}
