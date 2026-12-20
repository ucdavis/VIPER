/** Plain text for the HTML editor: special characters escaped and line breaks as <br> */
function plainTextToHtml(text: string): string {
    return text.replaceAll("&", "&amp;").replaceAll("<", "&lt;").replaceAll(">", "&gt;").replaceAll(/\r?\n/gu, "<br>")
}

/** The text an HTML body shows, to tell an empty editor from a written one */
function htmlText(html: string): string {
    return new DOMParser().parseFromString(html, "text/html").body.textContent ?? ""
}

export { htmlText, plainTextToHtml }
