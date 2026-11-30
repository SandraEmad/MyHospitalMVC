using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Mvc;

namespace MyHospitalMVC.Helpers
{
    public static class CustomHtmlHelpers
    {
        public static MvcHtmlString Image(this HtmlHelper helper, string fileName, string alt, string width, string height)
        {
            string src = string.IsNullOrEmpty(fileName)
                ? "~/Upload/Image/default-doctor.png"
                : "~/Upload/Image/" + fileName;

            TagBuilder builder = new TagBuilder("img");
            builder.MergeAttribute("src", VirtualPathUtility.ToAbsolute(src));
            builder.MergeAttribute("alt", alt ?? "");
            builder.MergeAttribute("width", width);
            builder.MergeAttribute("height", height);
            return MvcHtmlString.Create(builder.ToString(TagRenderMode.SelfClosing));
        }
    }
}