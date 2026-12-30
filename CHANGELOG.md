# Changelog

## [0.4.0](https://github.com/flashpi1/flashpi-dotnet/compare/v0.3.1...v0.4.0) (2026-12-30)


### Features

* links to ask an issuer's holder for the signature, and the events before it expires ([42f89c7](https://github.com/flashpi1/flashpi-dotnet/commit/42f89c7338443f0ab7ae8f6fe3e6ec73accc5bb8))
* links to ask an issuer's holder for the signature, and the events before it expires ([425f3a6](https://github.com/flashpi1/flashpi-dotnet/commit/425f3a687560fb1579d512a6615dab3ca2ac0c24))


### Bug fixes

* require System.Text.Json 10.0.16, which fixes two high severity advisories ([e688459](https://github.com/flashpi1/flashpi-dotnet/commit/e6884595165ea5587c37785a33bc517b61d46188))

## [0.3.1](https://github.com/flashpi1/flashpi-dotnet/compare/v0.3.0...v0.3.1) (2026-12-03)


### Bug fixes

* **models:** add the error codes of the SRI rules checked at issue ([8ddc49c](https://github.com/flashpi1/flashpi-dotnet/commit/8ddc49c0f7e478abbb622ed3df15c9b61dfaa217))
* **models:** the error codes of the SRI rules checked at issue ([06df65d](https://github.com/flashpi1/flashpi-dotnet/commit/06df65d6d94ca6b0e64bda040b520f2e26f5ae58))

## [0.3.0](https://github.com/flashpi1/flashpi-dotnet/compare/v0.2.3...v0.3.0) (2026-12-03)


### Features

* bulk exports and certificate deletion ([f190391](https://github.com/flashpi1/flashpi-dotnet/commit/f190391b6742fe0ec64395fe641af2eda66c2e27))
* **certificates:** delete a certificate ([39c9a5e](https://github.com/flashpi1/flashpi-dotnet/commit/39c9a5e5f93cf2f34f3d9acba0e7993dda8cd953))
* **exports:** add the bulk exports of an issuer's documents ([73ea476](https://github.com/flashpi1/flashpi-dotnet/commit/73ea476d314b1028a4c54d2619abdc55b57f6bf8))

## [0.2.3](https://github.com/flashpi1/flashpi-dotnet/compare/v0.2.2...v0.2.3) (2026-12-01)


### Bug fixes

* **models:** add the billing error codes insufficient_credits and credits_frozen ([7b5e329](https://github.com/flashpi1/flashpi-dotnet/commit/7b5e329fab6c4e4e0b74c89c97b746cd0eff88a5))
* **models:** add the billing error codes insufficient_credits and credits_frozen ([979d9b6](https://github.com/flashpi1/flashpi-dotnet/commit/979d9b65f4afc2d5fbf694ac195276bb745fd1f6))

## [0.2.2](https://github.com/flashpi1/flashpi-dotnet/compare/v0.2.1...v0.2.2) (2026-12-01)


### Bug fixes

* **models:** require the members of 2026-12-01 and name SriEnvironmentStatusKind ([8d4bf44](https://github.com/flashpi1/flashpi-dotnet/commit/8d4bf443a3a4f0a31bf5cfeaa8b48e86902943cb))
* **models:** sync the API contract of 2026-12-01 ([5a8b57f](https://github.com/flashpi1/flashpi-dotnet/commit/5a8b57f829656ad82150854c419b266b798580eb))

## [0.2.1](https://github.com/flashpi1/flashpi-dotnet/compare/v0.2.0...v0.2.1) (2026-11-25)


### Bug fixes

* **models:** sync the API contract of 2026-11-24 ([0946e1f](https://github.com/flashpi1/flashpi-dotnet/commit/0946e1ff5a76a8a9e22947917b1bd36d1750dcb5))

## [0.2.0](https://github.com/flashpi1/flashpi-dotnet/compare/v0.1.0...v0.2.0) (2026-11-18)


### Features

* **models:** let the last payment leave out its amount ([8c5c2ec](https://github.com/flashpi1/flashpi-dotnet/commit/8c5c2ec0813e530ecb6159b10ca4ee6581e0de16))

## 0.1.0 (2026-11-14)


### Features

* add the client and every operation of the API ([9f68159](https://github.com/flashpi1/flashpi-dotnet/commit/9f68159247ed41c3e22a111741e833c69b3e6f63))
* add the exceptions and the checks of keys and headers ([877ac1e](https://github.com/flashpi1/flashpi-dotnet/commit/877ac1ea0464d8b3718cf90ae465e2be6436f6b9))
* generate the models from the OpenAPI contract ([4df3090](https://github.com/flashpi1/flashpi-dotnet/commit/4df309075af231ec1fb1dd76984aef74146337e2))
* read the ten whole-number counters as int ([ce45448](https://github.com/flashpi1/flashpi-dotnet/commit/ce45448b6f60f9590e1e30ebc7b4cb669577a2db))
* verify the webhooks Flashpi sends ([480590c](https://github.com/flashpi1/flashpi-dotnet/commit/480590c4f45cc727700ac067e06d13d6bded5cfe))


### Bug fixes

* convert a null text to the empty enum value instead of throwing ([9d725d1](https://github.com/flashpi1/flashpi-dotnet/commit/9d725d179e4231f99ac91dfc628641f2a375561c))
* harden how an attempt fails and the request its answer keeps ([5f7b9b9](https://github.com/flashpi1/flashpi-dotnet/commit/5f7b9b968ac295f25a01106c093b72a3b323aa2e))
* harden the generator and hide the webhook signing secret ([d496cdd](https://github.com/flashpi1/flashpi-dotnet/commit/d496cdde9011c4aec5ae57a169ad3efffd10b795))
* keep the documentId of odd problem details and read only real dates ([6fbf1e5](https://github.com/flashpi1/flashpi-dotnet/commit/6fbf1e529aa9aace794b95b2aca8c4a512686056))
* lift .NET Framework's limit of 2 connections per server ([8b376c6](https://github.com/flashpi1/flashpi-dotnet/commit/8b376c6b6bdd9e525572d748dc9f943028b81ff3))
* read a null number, boolean or date as its default ([4988fcf](https://github.com/flashpi1/flashpi-dotnet/commit/4988fcf3ccf70a16460f26018ba28788ea08da81))
