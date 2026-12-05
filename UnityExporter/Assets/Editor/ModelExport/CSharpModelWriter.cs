using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

namespace SubnauticaModelTools.Editor
{
    internal static class CSharpModelWriter
    {
        private static bool IsIdentifier(string value)
        {
            return !string.IsNullOrEmpty(value) && Regex.IsMatch(value, @"^[A-Za-z_][A-Za-z0-9_]*$");
        }

        internal static bool ValidNames(string className, string modelNamespace)
        {
            return IsIdentifier(className) && !string.IsNullOrEmpty(modelNamespace) &&
                modelNamespace.Split('.').All(IsIdentifier);
        }

        internal static string DefaultClassName(string rootName)
        {
            string name = Regex.Replace(rootName ?? "", "[^A-Za-z0-9_]", "");
            if (!IsIdentifier(name)) name = "Model" + name;
            return name + "Model";
        }

        internal static void Write(string path, string className, string modelNamespace, ModelNode root)
        {
            if (!ValidNames(className, modelNamespace))
                throw new ArgumentException("Invalid C# class or namespace identifier.");
            var sb = new StringBuilder();
            sb.AppendLine("// Generated Subnautica model: references native assets only.");
            sb.AppendLine("using UnityEngine;");
            sb.AppendLine("using SubnauticaModelTools;");
            sb.Append("namespace ").AppendLine(string.Join(".", modelNamespace.Split('.').Select(x => "@" + x).ToArray()));
            sb.AppendLine("{");
            sb.Append("    public static class @").AppendLine(className);
            sb.AppendLine("    {");
            sb.AppendLine("        public static readonly ModelNode Data =");
            Node(sb, root, 3);
            sb.AppendLine(";");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            File.WriteAllText(path, sb.ToString(), new UTF8Encoding(false));
        }

        private static void Node(StringBuilder sb, ModelNode n, int level)
        {
            string pad = new string(' ', level * 4);
            string field = pad + "    ";
            sb.Append(pad).AppendLine("new ModelNode");
            sb.Append(pad).AppendLine("{");
            sb.Append(field).Append("name = ").Append(Quote(n.name)).AppendLine(",");
            sb.Append(field).Append("position = ").Append(V(n.position)).AppendLine(",");
            sb.Append(field).Append("rotation = ").Append(Q(n.rotation)).AppendLine(",");
            sb.Append(field).Append("scale = ").Append(V(n.scale)).AppendLine(",");
            sb.Append(field).Append("active = ").Append(B(n.active)).AppendLine(",");
            if (n.mesh != null)
            {
                var m = n.mesh;
                sb.Append(field).Append("mesh = new MeshSource { classId = ").Append(Quote(m.classId))
                    .Append(", siblingPath = new int[] { ").Append(string.Join(", ", m.siblingPath.Select(i => i.ToString(CultureInfo.InvariantCulture)).ToArray()))
                    .Append(" }, meshName = ").Append(Quote(m.meshName))
                    .Append(", rendererType = ").Append(Quote(m.rendererType))
                    .Append(", enabled = ").Append(B(m.enabled)).AppendLine(" },");
            }
            if (n.boxes.Length != 0)
            {
                sb.Append(field).AppendLine("boxes = new BoxData[]");
                sb.Append(field).AppendLine("{");
                foreach (var b in n.boxes)
                    sb.Append(field).Append("    new BoxData { center = ").Append(V(b.center)).Append(", size = ")
                        .Append(V(b.size)).Append(", enabled = ").Append(B(b.enabled))
                        .Append(", isTrigger = ").Append(B(b.isTrigger)).AppendLine(" },");
                sb.Append(field).AppendLine("},");
            }
            if (n.children.Length != 0)
            {
                sb.Append(field).AppendLine("children = new ModelNode[]");
                sb.Append(field).AppendLine("{");
                foreach (var child in n.children)
                {
                    Node(sb, child, level + 2);
                    sb.AppendLine(",");
                }
                sb.Append(field).AppendLine("},");
            }
            sb.Append(pad).Append("}");
        }

        private static string B(bool value) => value ? "true" : "false";
        private static string F(float value)
        {
            if (float.IsNaN(value) || float.IsInfinity(value))
                throw new InvalidOperationException("Non-finite transform or collider value.");
            return value.ToString("R", CultureInfo.InvariantCulture) + "f";
        }
        private static string V(Vector3 v) => "new Vector3(" + F(v.x) + ", " + F(v.y) + ", " + F(v.z) + ")";
        private static string Q(Quaternion q) => "new Quaternion(" + F(q.x) + ", " + F(q.y) + ", " + F(q.z) + ", " + F(q.w) + ")";
        private static string Quote(string value)
        {
            var sb = new StringBuilder();
            sb.Append('"');
            foreach (char c in value ?? "")
            {
                if (c == '\\' || c == '"') sb.Append('\\').Append(c);
                else if (char.IsControl(c)) sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                else sb.Append(c);
            }
            return sb.Append('"').ToString();
        }
    }
}
