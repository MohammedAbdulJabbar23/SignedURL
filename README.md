# StorageService File Upload API
---

## Requesting a Pre-Signed URL

### Endpoint

```
POST http://localhost:5257/api/upload-url
```

### Headers

```
Content-Type: application/json
x-api-key: <YOUR_API_KEY>
```

### Request Body

```json
{
  "fileName": "id1.jpeg",
  "contentType": "image/jpeg",
  "fileSizeBytes": 108914
}
```
### On Linux / Fedora

```bash
stat --format="%s" id1.jpeg
```

**Parameters:**
* `fileName`: Name of the file to upload
* `contentType`: MIME type (`image/jpeg`, `image/png`, `image/webp`, `image/gif`)
* `fileSizeBytes`: Exact size of the file in bytes

### Response

```json
{
    "success": true,
    "message": null,
    "data": {
        "uploadUrl": "http://localhost:5246/upload/tok_1e2640184f524445ae36e614e0512650",
        "uploadToken": "tok_1e2640184f524445ae36e614e0512650",
        "expiresAt": "2025-11-18T12:18:19.2730283+03:00",
        "maxSizeBytes": 5242880,
        "allowedContentTypes": [
            "image/jpeg",
            "image/png",
            "image/webp",
            "image/gif"
        ]
    }
}
```

**Response Fields:**
* `uploadUrl`: URL for file upload
* `uploadToken`: Token for validation, must match exactly
* `expiresAt`: Token expiration timestamp
* `maxSizeBytes`: Maximum allowed file size in bytes
* `allowedContentTypes`: Supported MIME types

---

## Uploading a File

### Endpoint

```
PUT {uploadUrl}
```

**Example:**

```
PUT http://localhost:5246/upload/tok_1e2640184f524445ae36e614e0512650
```

### Headers

```
Content-Type: application/octet-stream
```

### Body

* Binary content of the file
* In Postman: select **Body → binary → Choose File**

### Response

```json
{
    "success": true,
    "message": null,
    "data": {
        "imageId": "img_27a72535571a41038f0df268e14a9d0f",
        "uploadedAt": "2025-11-18T09:03:40.8006691Z",
        "fileSizeBytes": 108914
    }
}
```

**Response Fields:**
* `imageId`: Unique ID of the uploaded file
* `uploadedAt`: Timestamp of successful upload
* `fileSizeBytes`: Size of the uploaded file

---

## Measuring Actual File Size

### On Linux / Fedora

```bash
stat --format="%s" id1.jpeg
```

* Returns the exact size in bytes, e.g., `108914`
* Use this value for `fileSizeBytes` when requesting the pre-signed URL

---

## Quick Start Guide

1. **Get file size:**
   ```bash
   stat --format="%s" your-file.jpeg
   ```

2. **Request pre-signed URL:**
   ```bash
   curl -X POST http://localhost:5257/api/upload-url \
     -H "Content-Type: application/json" \
     -H "x-api-key: YOUR_API_KEY" \
     -d '{
       "fileName": "your-file.jpeg",
       "contentType": "image/jpeg",
       "fileSizeBytes": 108914
     }'
   ```

3. **Upload file:**
   ```bash
   curl -X PUT "http://localhost:5246/upload/tok_YOUR_TOKEN" \
     -H "Content-Type: application/octet-stream" \
     --data-binary "@your-file.jpeg"
   ```

---

## Error Handling

Common error scenarios:

* **Token expired**: Request a new pre-signed URL
* **File size mismatch**: Ensure `fileSizeBytes` matches the actual file size
* **Invalid content type**: Use only supported MIME types
* **File too large**: Maximum size is defined in `maxSizeBytes`

---

## Security Notes

* Pre-signed URLs expire after a set time period
* Upload tokens are single-use only
* Always validate file size before upload
* Only supported content types are allowed