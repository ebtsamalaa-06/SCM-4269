# SCM-4269 REST API Examples

## Authentication

All REST requests require a valid JWT access token.

PUT and DELETE require the Admin role.

## Create Rental

POST /rentals

Request:

{
  "resourceId": "4269-R1",
  "quantity": 2,
  "days": 3
}

Expected HTTP Status: 201

Response example:

{
  "id": 1,
  "resourceId": "4269-R1",
  "quantity": 2,
  "days": 3
}

## Get Rental

GET /rentals/1

Expected HTTP Status: 200

## Update Rental

PUT /rentals/1

Request:

{
  "resourceId": "4269-R1",
  "quantity": 3,
  "days": 3
}

Expected HTTP Status: 200

## Delete Rental

DELETE /rentals/1

Expected HTTP Status: 204

## Invalid Rental Duration

POST /rentals

Request:

{
  "resourceId": "4269-R1",
  "quantity": 2,
  "days": 5
}

Expected HTTP Status: 400

## Insufficient Credits

POST /rentals

Request:

{
  "resourceId": "4269-R1",
  "quantity": 5000,
  "days": 1
}

Expected HTTP Status: 409

## JWT Security

Missing or invalid token: 401

Valid non-admin token attempting PUT or DELETE: 403

## Resource Availability

GET /resources

Initial capacities:

- 4269-R1: 4289
- 4269-R2: 4294
- 4269-R3: 4299