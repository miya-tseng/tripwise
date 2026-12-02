Feature: Accounts
  As a traveler
  I want to sign in
  So that my trips are private and available on any device

  Scenario: Registering signs the traveler in
    When I register as "Mei" with a new email and the password "long-enough-1"
    Then the response status is 200
    And I am signed in as "Mei"

  Scenario: Signing out and in again
    Given I registered as "Mei" with a new email and the password "long-enough-1"
    When I sign out
    Then I am signed out
    When I sign in with the password "long-enough-1"
    Then the response status is 200
    And I am signed in as "Mei"

  Scenario: A wrong password is refused
    Given I registered as "Mei" with a new email and the password "long-enough-1"
    And I signed out
    When I sign in with the password "wrong-password"
    Then the response status is 401
    And the error code is "invalidCredentials"

  Scenario: An email can only be used once
    Given I registered as "Mei" with a new email and the password "long-enough-1"
    When I register again with the same email
    Then the response status is 400
    And the error code is "emailTaken"

  Scenario: A short password is refused
    When I register as "Mei" with a new email and the password "short"
    Then the response status is 400
    And the error code is "weakPassword"
    And the error argument "minLength" is "8"

  Scenario: Signed-out visitors cannot see trips
    When a signed-out visitor lists the trips
    Then the response status is 401

  Scenario: Google sign-in is offered only when it is set up
    When I ask which sign-in providers there are
    Then Google sign-in is not offered

  Scenario: Trips are private to their owner
    Given a trip "Tokyo" from 2021-05-01 to 2021-05-03 exists
    When another traveler gets the trip
    Then the response status is 404
    And another traveler does not see the trip in their list
