using System.Runtime.Serialization;

namespace MarquitoUtils.Main.Common.Enums
{
    public class EnumContentTypeAttr : EnumClass
    {
        public string CssClass { get; private set; } = "";

        public EnumContentTypeAttr(string cssClass)
        {
            this.CssClass = cssClass;
        }

        public string GetGridCssClass()
        {
            return "grid_" + this.CssClass;
        }
    }

    public static class EnumContentTypes
    {
        public static EnumContentTypeAttr Attr(this ColumnType contentType)
        {
            return EnumUtils.GetAttr<EnumContentTypeAttr, ColumnType>(contentType);
        }

        public static string GetCssClass(this ColumnType contentType)
        {
            EnumContentTypeAttr contentTypeAttr
                = EnumUtils.GetAttr<EnumContentTypeAttr, ColumnType>(contentType);
            return Attr(contentType).CssClass;
        }

        public static string GetGridCssClass(this ColumnType contentType)
        {
            return "grid_" + GetCssClass(contentType);
        }
    }

    [DataContract]
    public enum ColumnType
    {
        [EnumMember]
        [EnumContentTypeAttr("content_text")] Text,
        [EnumMember]
        [EnumContentTypeAttr("content_password")] Password,
        [EnumMember]
        [EnumContentTypeAttr("content_emailaddress")] EmailAddress,
        [EnumMember]
        [EnumContentTypeAttr("content_phonenumber")] PhoneNumber,
        [EnumMember]
        [EnumContentTypeAttr("content_number")] Number,
        [EnumMember]
        [EnumContentTypeAttr("content_currency")] Currency,
        [EnumMember]
        [EnumContentTypeAttr("content_boolean")] Boolean,
        [EnumMember]
        [EnumContentTypeAttr("content_binary")] Binary,
        [EnumMember]
        [EnumContentTypeAttr("content_date")] Date,
        [EnumMember]
        [EnumContentTypeAttr("content_time")] Time
    }
}
