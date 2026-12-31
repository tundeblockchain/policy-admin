export function downloadRates(id: string, file: Blob) {
  const url = URL.createObjectURL(file)
  try {
    const link = document.createElement('a')
    link.href = url
    link.download = 'rate-review-' + id + '.csv'
    link.click()
  } finally {
    // Let the browser enqueue the download before releasing the object URL.
    setTimeout(() => URL.revokeObjectURL(url), 0)
  }
}
