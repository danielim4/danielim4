# GIF opcional

O perfil não incorpora cenas de Golden Boy sem autorização de redistribuição. Com um GIF autorizado de Kintaro Oe, guarde a origem e a permissão, salve o arquivo como `assets/media/kintaro.gif` e verifique se a animação é autêntica e reproduz normalmente. Com ImageMagick, use `magick identify assets/media/kintaro.gif` para conferir se há mais de um quadro e `magick assets/media/kintaro.gif -coalesce null:` para decodificá-los.

Após validar a mídia, acrescente ao fim do README principal o bloco abaixo.

```html
<p align="center">
  <img src="assets/media/kintaro.gif" width="360" alt="Kintaro Oe"><br>
  How educational!
</p>
```
