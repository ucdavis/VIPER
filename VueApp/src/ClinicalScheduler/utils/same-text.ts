/** Whether two names or codes match, ignoring case and outer spaces; blank matches nothing */
const sameText = (a: string | null, b: string | null) =>
    a !== null && a.trim() !== "" && a.trim().toLowerCase() === b?.trim().toLowerCase()

export { sameText }
