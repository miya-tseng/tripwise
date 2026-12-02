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

  Scenario: A forgotten password can be reset from the emailed link
    Given I registered as "Mei" with a new email and the password "long-enough-1"
    And I signed out
    When I ask to reset my password
    Then the response status is 204
    And I get an email with a reset link
    When I open the reset link and choose the password "brand-new-pass"
    Then the response status is 200
    And I am signed in as "Mei"
    When I sign out
    And I sign in with the password "brand-new-pass"
    Then the response status is 200

  Scenario: Asking to reset an unknown email looks the same but sends nothing
    When someone asks to reset the password of an unknown email
    Then the response status is 204
    And no email is sent to it

  Scenario: A reset link works only once
    Given I registered as "Mei" with a new email and the password "long-enough-1"
    And I asked to reset my password
    And I reset my password to "brand-new-pass" from the link
    When I open the reset link and choose the password "another-new-pass"
    Then the response status is 400
    And the error code is "invalidResetLink"

  Scenario: A made-up reset link is refused
    Given I registered as "Mei" with a new email and the password "long-enough-1"
    When I choose the password "brand-new-pass" with a made-up reset link
    Then the response status is 400
    And the error code is "invalidResetLink"

  Scenario: The new password must be long enough
    Given I registered as "Mei" with a new email and the password "long-enough-1"
    And I asked to reset my password
    When I open the reset link and choose the password "short"
    Then the response status is 400
    And the error code is "weakPassword"

  Scenario: Reset emails cannot be asked for over and over
    Given I registered as "Mei" with a new email and the password "long-enough-1"
    When I ask to reset my password 6 times
    Then the response status is 429
    And the error code is "tooManyRequests"
    And I get 5 reset emails
