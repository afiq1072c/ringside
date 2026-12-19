using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using Ringside.Career;

namespace Ringside.Tests
{
    /// <summary>
    /// The Unity save serializer is JsonUtility (Ringside.UI.JsonSaveSerializer). JsonUtility only writes public
    /// instance fields of [Serializable] classes, List&lt;T&gt; / T[] (not nested), primitives, strings and enums,
    /// and silently DROPS everything else (Dictionary, properties, private fields, readonly fields, interfaces).
    /// These tests walk CareerSave's whole type graph so a new field that JsonUtility would lose fails here first.
    /// </summary>
    public class SaveSchemaTests
    {
        const int JsonUtilityMaxDepth = 10;

        [Test]
        public void CareerSave_TypeGraph_IsJsonUtilityFriendly()
        {
            var problems = new List<string>();
            int depth = Walk(typeof(CareerSave), "CareerSave", new HashSet<Type>(), problems, 0);
            Assert.IsEmpty(problems, "Fields JsonUtility would drop or can't read:\n" + string.Join("\n", problems));
            Assert.LessOrEqual(depth, JsonUtilityMaxDepth, "Save nesting is deeper than JsonUtility's limit");
        }

        static bool IsLeaf(Type t) =>
            t.IsPrimitive || t.IsEnum || t == typeof(string);

        static int Walk(Type t, string path, HashSet<Type> stack, List<string> problems, int depth)
        {
            if (IsLeaf(t)) return depth;
            if (stack.Contains(t)) { problems.Add(path + ": recursive type " + t.Name); return depth; }
            if (!t.IsClass || t.IsAbstract || t.IsInterface) { problems.Add(path + ": " + t.Name + " is not a concrete class"); return depth; }
            if (t.GetCustomAttribute<SerializableAttribute>() == null && !t.IsSerializable) problems.Add(path + ": " + t.Name + " is missing [Serializable]");
            stack.Add(t);
            int max = depth;
            foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic))
            {
                string fp = path + "." + f.Name;
                if (f.IsNotSerialized) continue;
                bool hasSerializeField = false;
                foreach (var a in f.GetCustomAttributes(true)) if (a.GetType().Name == "SerializeField") hasSerializeField = true;
                if (!f.IsPublic && !hasSerializeField) { problems.Add(fp + ": non-public field (or auto-property) is not saved"); continue; }
                if (f.IsInitOnly) { problems.Add(fp + ": readonly field is not saved"); continue; }
                max = Math.Max(max, CheckFieldType(f.FieldType, fp, stack, problems, depth + 1));
            }
            stack.Remove(t);
            return max;
        }

        static int CheckFieldType(Type ft, string path, HashSet<Type> stack, List<string> problems, int depth)
        {
            if (IsLeaf(ft)) return depth;
            Type element = null;
            if (ft.IsArray)
            {
                if (ft.GetArrayRank() != 1) { problems.Add(path + ": multi-dimensional array"); return depth; }
                element = ft.GetElementType();
            }
            else if (ft.IsGenericType)
            {
                if (ft.GetGenericTypeDefinition() != typeof(List<>)) { problems.Add(path + ": " + ft.Name + " (only List<T> is supported)"); return depth; }
                element = ft.GetGenericArguments()[0];
            }
            if (element != null)
            {
                if (element.IsArray || (element.IsGenericType && element.GetGenericTypeDefinition() == typeof(List<>)))
                {
                    problems.Add(path + ": nested collections are not supported");
                    return depth;
                }
                return IsLeaf(element) ? depth : Walk(element, path + "[]", stack, problems, depth);
            }
            if (ft == typeof(object) || typeof(Delegate).IsAssignableFrom(ft)) { problems.Add(path + ": " + ft.Name + " can't be serialized"); return depth; }
            return Walk(ft, path, stack, problems, depth);
        }

        [Test]
        public void NewCareer_ProducesASaveWithNoNullCollections()
        {
            // JsonUtility never writes null for nested classes / lists; a fresh career must already be in that shape
            // so a save → load round trip in Unity reads back identically.
            var cm = CareerManager.NewCareer(new CareerOptions { Seed = 7, Name = "Schema" });
            var problems = new List<string>();
            CheckNoNulls(cm.Save, "CareerSave", problems, 0);
            Assert.IsEmpty(problems, string.Join("\n", problems));
        }

        static void CheckNoNulls(object o, string path, List<string> problems, int depth)
        {
            if (o == null || depth > JsonUtilityMaxDepth) return;
            var t = o.GetType();
            if (IsLeaf(t)) return;
            if (o is System.Collections.IList list)
            {
                for (int i = 0; i < list.Count && i < 3; i++) CheckNoNulls(list[i], path + "[" + i + "]", problems, depth + 1);
                return;
            }
            foreach (var f in t.GetFields(BindingFlags.Instance | BindingFlags.Public))
            {
                var v = f.GetValue(o);
                if (v == null && f.FieldType != typeof(string)) problems.Add(path + "." + f.Name + " is null");
                else if (v == null) problems.Add(path + "." + f.Name + " (string) is null");
                else CheckNoNulls(v, path + "." + f.Name, problems, depth + 1);
            }
        }
    }
}
