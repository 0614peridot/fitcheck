FitCheck image preview setup

Primary source order:
- `Assets/StreamingAssets/<requested file name>`
- project root relative path if the requested value already includes folders
- `fitcheck_test_image/<requested file name>`
- `Assets/StreamingAssets/front-1.jpg`
- `fitcheck_test_image/front-1.jpg`

Current default:
- `front-1.jpg`

Development note:
- If no product-specific preview image exists yet, the AR fitting screen falls back to `D:\Fitcheck\fitcheck_test_image\front-1.jpg`.
