export async function upload(form, endpoint) {
    const selected = form.querySelector('input[type=file]').files;
    const token = form.querySelector('input[name=__RequestVerificationToken]').value;
    const data = new FormData();
    for (const file of selected) data.append("source", file, file.name);
    try {
        const reply = await fetch(endpoint, {
            method: "POST",
            headers: { RequestVerificationToken: token },
            body: data
        });
        if (!reply.ok) return { error: await reply.text() || "The upload was rejected." };
        return await reply.json();
    } catch {
        return { error: "Could not complete the upload. Try again." };
    }
}
